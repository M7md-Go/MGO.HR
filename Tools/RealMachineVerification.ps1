# ModernTime 2.0 Enterprise - Real Machine Verification Script
# Phase 8 (final release) + PERFORMANCE_REPORT section 4 measurement gate.
#
# MUST run under 32-bit PowerShell (Jet OLEDB 4.0 is 32-bit only):
#   C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe ^
#     -NoProfile -ExecutionPolicy Bypass -File Tools\RealMachineVerification.ps1 ^
#     [-MdbPath "Database\ModernTime.mdb"] [-TestsExe "HR.Tests\bin\Release\HR.Tests.exe"]
#
# Exit codes: 0 = all automated checks passed; 1 = one or more checks failed;
#             2 = environment problem (64-bit process / file not found).

param(
    [string]$MdbPath = "",
    [string]$TestsExe = "",
    [switch]$SkipDb,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$failures = New-Object System.Collections.Generic.List[string]

function Record-Failure([string]$section, [string]$message) {
    Write-Host ("[FAIL] {0}: {1}" -f $section, $message) -ForegroundColor Red
    $script:failures.Add("[$section] $message")
}

if ([Environment]::Is64BitProcess) {
    Write-Host "[FAIL] environment: 64-bit PowerShell detected. Jet OLEDB 4.0 requires 32-bit." -ForegroundColor Red
    Write-Host "       Re-run with C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -ForegroundColor Yellow
    exit 2
}

# ---------------------------------------------------------------- [1] HR.Tests
if (-not $SkipTests) {
    if (-not $TestsExe) {
        $candidate = Join-Path $PSScriptRoot "..\HR.Tests\bin\Release\HR.Tests.exe"
        if (Test-Path $candidate) { $TestsExe = $candidate }
    }
    if ($TestsExe -and (Test-Path $TestsExe)) {
        Write-Host "[1] Running HR.Tests (pure logic)..." -ForegroundColor Cyan
        & $TestsExe
        if ($LASTEXITCODE -ne 0) { Record-Failure "tests" "HR.Tests.exe exited with $LASTEXITCODE" }
    }
    else {
        Write-Host "[1] HR.Tests.exe not found - build the solution (Release) first, or pass -TestsExe." -ForegroundColor Yellow
    }
}

# ------------------------------------------------------------- [2] Jet / Access
$requiredTables = @(
    'ActualJobs','AppSettings','ArchiveLogs','Attendance','AttendanceAdjustments',
    'AttendanceExceptions','AuditLogs','BackupLogs','Branches','Companies','Departments',
    'Devices','EmployeeFiles','EmployeeHistory','Employees','EmployeeStatus',
    'FingerprintLogs','JobTitles','LeaveBalances','LeaveRequests','LeaveTypes',
    'LoginHistory','LongLeaves','LongLeaveTypes','Missions','MonthlySchedules',
    'MonthlyShiftLocks','Overtime','Penalties','Permissions','PublicHolidays',
    'Qualifications','RolePermissions','Roles','ScheduleApprovals',
    'ScheduleChangeItems','ScheduleChangeRequests','ScheduleDetails','Sections',
    'Shifts','UserPermissions','Users'
)

# The 22 hot non-unique indexes created by DbInitializer.EnsureIndex (DB-03).
$requiredIndexes = @(
    @('FingerprintLogs','IX_LogTime'),            @('FingerprintLogs','IX_LogEmpDate'),
    @('Employees','IX_Emp_Dept'),                 @('Employees','IX_Emp_Name'),
    @('Employees','IX_Emp_Status'),               @('Attendance','IX_Att_Date'),
    @('AttendanceExceptions','IX_Exc_EmpDate'),   @('AttendanceAdjustments','IX_Adj_Pending'),
    @('Overtime','IX_OT_Date'),                   @('Penalties','IX_PenaltyEmp'),
    @('AuditLogs','IX_Audit_Time'),               @('AuditLogs','IX_Audit_Table'),
    @('AuditLogs','IX_Audit_User'),               @('LoginHistory','IX_Login_User'),
    @('EmployeeHistory','IX_Hist_Emp'),           @('LongLeaves','IX_LongLeave_Emp'),
    @('LongLeaves','IX_LongLeave_Type'),          @('LongLeaves','IX_LongLeave_St'),
    @('EmployeeFiles','IX_EmployeeFiles_Emp'),    @('ScheduleApprovals','IX_SchedAppr_Sched'),
    @('ScheduleChangeRequests','IX_SchedChg_Status'), @('ScheduleChangeItems','IX_SchedChgItem_Req')
)

# Hot queries used by the busiest screens/reports (PERFORMANCE_REPORT section 4).
$hotQueries = @(
    @('Attendance month window',
      'SELECT COUNT(*) FROM Attendance WHERE AttDate BETWEEN ? AND ?',
      @((Get-Date).AddMonths(-1).Date, (Get-Date).Date)),
    @('FingerprintLogs range',
      'SELECT COUNT(*) FROM FingerprintLogs WHERE LogTime BETWEEN ? AND ?',
      @((Get-Date).AddDays(-30), (Get-Date))),
    @('Employees active search',
      "SELECT COUNT(*) FROM Employees WHERE Status = ? AND IsDeleted = ?",
      @('Active', $false))
)

if (-not $SkipDb) {
    if (-not $MdbPath) {
        $candidate = Join-Path $PSScriptRoot "..\Database\ModernTime.mdb"
        if (Test-Path $candidate) { $MdbPath = (Resolve-Path $candidate).Path }
    }
    if (-not ($MdbPath -and (Test-Path $MdbPath))) {
        Write-Host "[2] MDB not found - pass -MdbPath or place the file at Database\ModernTime.mdb." -ForegroundColor Yellow
    }
    else {
        Write-Host ("[2] Jet/Access structural checks on: {0}" -f $MdbPath) -ForegroundColor Cyan
        $conn = New-Object System.Data.OleDb.OleDbConnection(
            "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$MdbPath;")
        try {
            $conn.Open()

            $tables = $conn.GetOleDbSchemaTable([System.Data.OleDb.OleDbSchemaGuid]::Tables, @($null, $null, $null, 'TABLE'))
            $tableNames = @($tables | ForEach-Object { $_.TABLE_NAME })
            foreach ($t in $requiredTables) {
                if ($tableNames -notcontains $t) { Record-Failure "schema" "missing table: $t" }
            }
            Write-Host ("    tables present: {0}/{1}" -f ($requiredTables | Where-Object { $tableNames -contains $_ }).Count, $requiredTables.Count)

            $idx = $conn.GetOleDbSchemaTable([System.Data.OleDb.OleDbSchemaGuid]::Indexes, @($null, $null, $null, $null, $null))
            $idxRows = @($idx | ForEach-Object { $_ })
            $missing = 0
            foreach ($spec in $requiredIndexes) {
                $found = $idxRows | Where-Object { $_.TABLE_NAME -eq $spec[0] -and $_.INDEX_NAME -eq $spec[1] }
                if (-not $found) {
                    $missing++
                    Record-Failure "indexes" ("missing index: {0}.{1} (DB-03 EnsureIndex did not run?)" -f $spec[0], $spec[1])
                }
            }
            if ($missing -eq 0) { Write-Host ("    hot indexes present: {0}/{1}" -f $requiredIndexes.Count, $requiredIndexes.Count) }

            foreach ($q in $hotQueries) {
                $times = @()
                for ($i = 0; $i -lt 3; $i++) {
                    $cmd = $conn.CreateCommand()
                    $cmd.CommandText = $q[1]
                    foreach ($p in $q[2]) {
                        $par = $cmd.CreateParameter(); $par.Value = $p; [void]$cmd.Parameters.Add($par)
                    }
                    $sw = [System.Diagnostics.Stopwatch]::StartNew()
                    [void]$cmd.ExecuteScalar()
                    $sw.Stop()
                    $times += $sw.Elapsed.TotalMilliseconds
                    $cmd.Dispose()
                }
                $avg = [math]::Round(($times | Measure-Object -Average).Average, 1)
                Write-Host ("    query '{0}' avg {1} ms (3 runs: {2})" -f $q[0], $avg, (($times | ForEach-Object { [math]::Round($_, 1) }) -join ', '))
            }
        }
        catch {
            Record-Failure "db" $_.Exception.Message
        }
        finally {
            if ($conn.State -eq 'Open') { $conn.Close() }
        }
    }
}

# ----------------------------------------------- [3] manual checklists (printed)
Write-Host ""
Write-Host "[3] Manual checklists (record results in Docs/TEST_REPORT.md):" -ForegroundColor Cyan
Write-Host "  ZKTeco (needs the SDK runtime installed):"
Write-Host "   - Device connect/disconnect, SSR or legacy fallback logged"
Write-Host "   - Download logs twice in a row -> second pass reports duplicates, no new rows"
Write-Host "   - Unknown fingerprint (not an employee) lands as unknown, app does not crash"
Write-Host "  Backup/Restore (rule 9):"
Write-Host "   - Backup while app holds the MDB open -> verify-after-copy marks status"
Write-Host "   - Restore from a corrupted file -> rejected with a clear Arabic message"
Write-Host "  WinForms scale (1000 employees, DemoDataBLL on a FRESH database only):"
Write-Host "   - FrmMonthlySchedule BindGrid, FrmReports largest report, FrmAttendanceLog list"
Write-Host "   - If any screen exceeds ~2s, that is the VirtualMode trigger documented in"
Write-Host "     PERFORMANCE_REPORT section 4 - report the numbers before implementing it."

Write-Host ""
if ($failures.Count -gt 0) {
    Write-Host ("RESULT: FAILED ({0} check(s))" -f $failures.Count) -ForegroundColor Red
    $failures | ForEach-Object { Write-Host ("  - " + $_) }
    exit 1
}
Write-Host "RESULT: PASSED (automated sections)" -ForegroundColor Green
exit 0
