[CmdletBinding()]
param(
    [string]$DataFolder = (Join-Path $env:ProgramData 'MGO.HR'),
    [string]$DatabasePath = (Join-Path (Join-Path $DataFolder 'Database') 'ModernTime.mdb'),
    [switch]$WriteTest
)

$script:Passed = 0
$script:Failed = 0
$script:Blocked = 0
$script:UsersSid = 'S-1-5-32-545'

function Write-Pass {
    param([string]$Message)
    $script:Passed++
    Write-Host "[PASS] $Message"
}

function Write-Fail {
    param([string]$Message)
    $script:Failed++
    Write-Host "[FAIL] $Message"
}

function Write-Blocked {
    param([string]$Message)
    $script:Blocked++
    Write-Host "[BLOCKED] $Message"
}

function Get-UsersAcl {
    param([string]$Path)
    $security = [System.IO.Directory]::GetAccessControl($Path)
    $rules = $security.GetAccessRules($true, $true, [System.Security.Principal.SecurityIdentifier])
    $rights = [int]0
    $denied = $false
    foreach ($rule in $rules) {
        if ($rule.IdentityReference.Value -eq $script:UsersSid) {
            if ($rule.AccessControlType -eq [System.Security.AccessControl.AccessControlType]::Deny) {
                $denied = $true
            } else {
                $rights = $rights -bor [int]$rule.FileSystemRights
            }
        }
    }
    return @{ Rights = $rights; Denied = $denied }
}

function Test-FolderRights {
    param(
        [string]$Path,
        [int]$Required,
        [int]$Forbidden,
        [string]$Label
    )
    if (!(Test-Path -LiteralPath $Path -PathType Container)) {
        Write-Fail "$Label folder is missing: $Path"
        return
    }
    try {
        $acl = Get-UsersAcl -Path $Path
    } catch {
        Write-Fail "$Label ACL read failed: $Path — $($_.Exception.Message)"
        return
    }
    if ($acl.Denied) {
        Write-Fail "$Label has an explicit Users deny rule: $Path"
        return
    }
    $missing = $Required -band (-bnot $acl.Rights)
    if ($missing -ne 0) {
        Write-Fail "$Label missing Users rights 0x$($missing.ToString('X')): $Path"
    } else {
        Write-Pass "$Label required Users rights present: $Path"
    }
    $forbiddenPresent = $acl.Rights -band $Forbidden
    if ($forbiddenPresent -ne 0) {
        Write-Fail "$Label has forbidden Users rights 0x$($forbiddenPresent.ToString('X')): $Path"
    }
}

function Test-WriteFolder {
    param([string]$Path)
    $tempPath = Join-Path $Path ([System.IO.Path]::GetRandomFileName())
    try {
        [System.IO.File]::WriteAllText($tempPath, 'v251-write-test')
        $content = [System.IO.File]::ReadAllText($tempPath)
        if ($content -ne 'v251-write-test') {
            throw 'Temporary file content mismatch.'
        }
        Write-Pass "Write/read succeeded: $Path"
    } catch {
        Write-Fail "Write/read failed: $Path — $($_.Exception.Message)"
        return
    }
    try {
        [System.IO.File]::Delete($tempPath)
        Write-Pass "Temporary file cleanup succeeded: $tempPath"
    } catch {
        Write-Blocked "Write passed but temporary file cleanup needs Administrator: $tempPath"
    }
}

function Test-JetDatabase {
    param([string]$Path)
    if (Get-Process -Name ModernTime -ErrorAction SilentlyContinue) {
        Write-Blocked 'Close ModernTime before running the Jet read test.'
        return
    }
    if ([Environment]::Is64BitProcess) {
        Write-Blocked 'Jet OLEDB 4.0 requires 32-bit PowerShell: C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe'
        return
    }
    $connection = $null
    try {
        $builder = New-Object System.Data.OleDb.OleDbConnectionStringBuilder
        $builder.Provider = 'Microsoft.Jet.OLEDB.4.0'
        $builder.DataSource = $Path
        $builder['Persist Security Info'] = $false
        $connection = New-Object System.Data.OleDb.OleDbConnection($builder.ConnectionString)
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = 'SELECT COUNT(*) FROM Employees'
        $command.ExecuteScalar() | Out-Null
        Write-Pass "Jet database opened and Employees query succeeded: $Path"
    } catch {
        Write-Fail "Jet database test failed: $Path — $($_.Exception.Message)"
    } finally {
        if ($connection -ne $null) {
            if ($connection.State -eq [System.Data.ConnectionState]::Open) {
                $connection.Close()
            }
            $connection.Dispose()
        }
    }
}

$readExecute = [int][System.Security.AccessControl.FileSystemRights]::ReadAndExecute
$createDirectories = [int][System.Security.AccessControl.FileSystemRights]::CreateDirectories
$write = [int][System.Security.AccessControl.FileSystemRights]::Write
$writeData = [int][System.Security.AccessControl.FileSystemRights]::WriteData
$append = [int][System.Security.AccessControl.FileSystemRights]::AppendData
$modify = [int][System.Security.AccessControl.FileSystemRights]::Modify
$fullControl = [int][System.Security.AccessControl.FileSystemRights]::FullControl
$delete = [int][System.Security.AccessControl.FileSystemRights]::Delete
$deleteSubfolders = [int][System.Security.AccessControl.FileSystemRights]::DeleteSubdirectoriesAndFiles
$changePermissions = [int][System.Security.AccessControl.FileSystemRights]::ChangePermissions
$takeOwnership = [int][System.Security.AccessControl.FileSystemRights]::TakeOwnership
$administrative = $fullControl -bor $delete -bor $deleteSubfolders -bor $changePermissions -bor $takeOwnership

Write-Host "DataFolder: $DataFolder"
Write-Host "DatabasePath: $DatabasePath"

if (Test-Path -LiteralPath $DataFolder -PathType Container) {
    Test-FolderRights -Path $DataFolder -Required ($readExecute -bor $createDirectories) -Forbidden ($writeData -bor $append -bor $administrative) -Label 'Data root'
} else {
    Write-Fail "Data root is missing: $DataFolder"
}

$requiredByFolder = @{
    'Database' = $modify
    'Backups' = $modify
    'Logs' = $readExecute -bor $write -bor $append
    'Photos' = $readExecute -bor $write
    'Attachments' = $readExecute -bor $write
    'Archive' = $readExecute -bor $write
    'EmployeeFiles' = $readExecute -bor $write
}

foreach ($name in @('Database', 'Logs', 'Backups', 'Photos', 'Attachments', 'Archive', 'EmployeeFiles')) {
    $path = Join-Path $DataFolder $name
    $forbidden = $administrative
    if ($name -eq 'Database' -or $name -eq 'Backups') {
        $forbidden = $fullControl -bor $changePermissions -bor $takeOwnership
    }
    Test-FolderRights -Path $path -Required $requiredByFolder[$name] -Forbidden $forbidden -Label $name
    if ($WriteTest) {
        if (Get-Process -Name ModernTime -ErrorAction SilentlyContinue) {
            Write-Blocked "Close ModernTime before write tests: $path"
        } else {
            Test-WriteFolder -Path $path
        }
    }
}

if (Test-Path -LiteralPath $DatabasePath -PathType Leaf) {
    Test-JetDatabase -Path $DatabasePath
} else {
    Write-Blocked "Database not found; first-run creation was not verified: $DatabasePath"
}

Write-Host "Summary: $script:Passed passed, $script:Failed failed, $script:Blocked blocked."
if ($script:Failed -gt 0) {
    exit 1
}
if ($script:Blocked -gt 0) {
    exit 2
}
exit 0
