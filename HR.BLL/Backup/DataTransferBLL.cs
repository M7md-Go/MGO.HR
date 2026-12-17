using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Text;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL
{
    /// <summary>Outcome of transferring one table (M5 data-transfer report row).</summary>
    public class TableTransferResult
    {
        public string TableName { get; set; }
        public int RowsRead { get; set; }
        public int RowsInserted { get; set; }
        public bool MissingInSource { get; set; }
        public string Error { get; set; }
    }

    /// <summary>Aggregated outcome of one Access → PostgreSQL transfer run.</summary>
    public class DataTransferReport
    {
        public string PreTransferBackupPath { get; set; }
        public List<TableTransferResult> Tables { get { return _tables; } }
        private readonly List<TableTransferResult> _tables = new List<TableTransferResult>();

        public bool Success
        {
            get
            {
                foreach (TableTransferResult result in _tables)
                {
                    if (result.Error != null)
                    {
                        return false;
                    }
                }
                return _tables.Count > 0;
            }
        }

        public int TotalRowsRead
        {
            get
            {
                int total = 0;
                foreach (TableTransferResult result in _tables) { total += result.RowsRead; }
                return total;
            }
        }

        public int TotalRowsInserted
        {
            get
            {
                int total = 0;
                foreach (TableTransferResult result in _tables) { total += result.RowsInserted; }
                return total;
            }
        }

        public int FailedTableCount
        {
            get
            {
                int total = 0;
                foreach (TableTransferResult result in _tables)
                {
                    if (result.Error != null) { total++; }
                }
                return total;
            }
        }

        /// <summary>Arabic, screen-ready multi-line summary (no secrets involved).</summary>
        public string SummaryText()
        {
            StringBuilder text = new StringBuilder();
            text.Append("\u0646\u062a\u064a\u062c\u0629 \u0646\u0642\u0644 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u0645\u0646 Access \u0625\u0644\u0649 PostgreSQL:\n");
            text.Append("\u0646\u0633\u062e\u0629 \u0623\u0645\u0627\u0646 \u0642\u0628\u0644 \u0627\u0644\u0646\u0642\u0644: ").Append(PreTransferBackupPath ?? "-").Append("\n");
            int transferred = 0, skipped = 0;
            StringBuilder missing = new StringBuilder();
            foreach (TableTransferResult result in _tables)
            {
                if (result.MissingInSource)
                {
                    skipped++;
                    if (missing.Length > 0) { missing.Append(", "); }
                    missing.Append(result.TableName);
                    continue;
                }
                if (result.Error != null)
                {
                    text.Append("\u2717 ").Append(result.TableName).Append(" \u2014 \u0641\u0634\u0644: ").Append(result.Error).Append("\n");
                }
                else
                {
                    text.Append("\u2713 ").Append(result.TableName).Append(": ")
                        .Append(result.RowsInserted.ToString(CultureInfo.InvariantCulture))
                        .Append(" \u0635\u0641\u0651\n");
                    transferred++;
                }
            }
            if (skipped > 0)
            {
                text.Append("\u062c\u062f\u0627\u0648\u0644 \u063a\u0627\u0626\u0628\u0629 \u0639\u0646 \u0627\u0644\u0645\u0635\u062f\u0631 \u0648\u062a\u0645 \u062a\u062c\u0627\u0648\u0632\u0647\u0627 (")
                    .Append(skipped.ToString(CultureInfo.InvariantCulture)).Append("): ")
                    .Append(missing.ToString()).Append("\n");
            }
            text.Append("\u0627\u0644\u0625\u062c\u0645\u0627\u0644\u064a: ").Append(transferred.ToString(CultureInfo.InvariantCulture))
                .Append(" \u062c\u062f\u0648\u0644\u064b\u0627\u060c ").Append(TotalRowsInserted.ToString(CultureInfo.InvariantCulture))
                .Append(" \u0635\u0641\u0651 \u0645\u0646 ").Append(TotalRowsRead.ToString(CultureInfo.InvariantCulture))
                .Append(" \u2014 ").Append(Success ? "\u0627\u0644\u0646\u0642\u0644 \u0627\u0643\u062a\u0645\u0644 \u0628\u0646\u062c\u0627\u062d." : "\u0627\u0644\u0646\u0642\u0644 \u0644\u0645 \u064a\u0623\u062a\u0645\u0645 \u0628\u0627\u0643\u062a\u0645\u0627\u0644.");
            return text.ToString();
        }
    }

    /// <summary>
    /// M5 data-transfer tool: copies the rows of an Access MDB into the saved,
    /// already-initialized PostgreSQL database. Safety contract (multi-database
    /// master prompt §10): a PreTransfer backup of the source MDB is mandatory,
    /// a NON-EMPTY target table aborts the whole run (no silent destruction —
    /// re-checked inside every per-table transaction), each table is inserted
    /// in one transaction in FK-dependency order, the inserted row count must
    /// equal the read row count or the table rolls back, and identity columns
    /// are re-synchronised with setval after every populated table. Changing
    /// engines NEVER migrates data automatically; this tool is the explicit,
    /// permission-checked, audited exception.
    /// </summary>
    public static class DataTransferBLL
    {
        /// <summary>
        /// Insert order = the FK-dependency order of Database/PostgreSQL_Schema.sql
        /// (declaration order; every parent precedes its children). SchemaVersion
        /// is PostgreSQL-internal and is deliberately never transferred.
        /// </summary>
        public static readonly string[] TransferOrder = new string[]
        {
            "Companies", "Branches", "Departments", "Sections", "JobTitles", "ActualJobs",
            "Qualifications", "EmployeeStatus", "Employees", "Shifts", "MonthlySchedules",
            "ScheduleDetails", "Devices", "FingerprintLogs", "Attendance", "AttendanceExceptions",
            "AttendanceAdjustments", "Overtime", "LeaveTypes", "LeaveRequests", "LeaveBalances",
            "Missions", "Penalties", "PublicHolidays", "MonthlyShiftLocks", "Roles", "Permissions",
            "RolePermissions", "Users", "UserPermissions", "LoginHistory", "EmployeeHistory",
            "AuditLogs", "AppSettings", "BackupLogs", "ArchiveLogs", "LongLeaveTypes", "LongLeaves",
            "EmployeeFiles", "ScheduleApprovals", "ScheduleChangeRequests", "ScheduleChangeItems"
        };

        /// <summary>
        /// Identity (GENERATED ... AS IDENTITY) PK column per transferred table;
        /// AppSettings (natural text key SettingKey) has none. Verified against
        /// PostgreSQL_Schema.sql PRIMARY KEY declarations (M5 survey).
        /// </summary>
        public static readonly Dictionary<string, string> IdentityColumns =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Companies", "CompanyId" },
            { "Branches", "BranchId" },
            { "Departments", "DepartmentId" },
            { "Sections", "SectionId" },
            { "JobTitles", "JobTitleId" },
            { "ActualJobs", "ActualJobId" },
            { "Qualifications", "QualificationId" },
            { "EmployeeStatus", "EmployeeStatusId" },
            { "Employees", "EmployeeId" },
            { "Shifts", "ShiftId" },
            { "MonthlySchedules", "ScheduleId" },
            { "ScheduleDetails", "DetailId" },
            { "Devices", "DeviceId" },
            { "FingerprintLogs", "LogId" },
            { "Attendance", "AttendanceId" },
            { "AttendanceExceptions", "ExceptionId" },
            { "AttendanceAdjustments", "AdjustmentId" },
            { "Overtime", "OvertimeId" },
            { "LeaveTypes", "LeaveTypeId" },
            { "LeaveRequests", "LeaveId" },
            { "LeaveBalances", "BalanceId" },
            { "Missions", "MissionId" },
            { "Penalties", "PenaltyId" },
            { "PublicHolidays", "HolidayId" },
            { "MonthlyShiftLocks", "LockId" },
            { "Roles", "RoleId" },
            { "Permissions", "PermissionId" },
            { "RolePermissions", "RolePermissionId" },
            { "Users", "UserId" },
            { "UserPermissions", "UserPermissionId" },
            { "LoginHistory", "LoginId" },
            { "EmployeeHistory", "HistoryId" },
            { "AuditLogs", "AuditId" },
            { "BackupLogs", "BackupId" },
            { "ArchiveLogs", "ArchiveId" },
            { "LongLeaveTypes", "LongLeaveTypeId" },
            { "LongLeaves", "LongLeaveId" },
            { "EmployeeFiles", "FileId" },
            { "ScheduleApprovals", "ApprovalId" },
            { "ScheduleChangeRequests", "RequestId" },
            { "ScheduleChangeItems", "ItemId" }
        };

        public static DataTransferReport TransferAccessToPostgreSql(string mdbPath, Action<string> progress)
        {
            AppContext.RequireAnyPermission(new string[] { "Database.Manage", "Settings.Manage" });
            if (progress == null)
            {
                progress = delegate { };
            }
            if (string.IsNullOrWhiteSpace(mdbPath) || !File.Exists(mdbPath))
            {
                throw new BusinessException("\u0645\u0644\u0641 \u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a Access \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f: " + (mdbPath ?? string.Empty));
            }
            if (!Db.IsPostgreSqlActive)
            {
                throw new BusinessException("\u0627\u0644\u0646\u0642\u0644 \u064a\u062a\u0637\u0644\u0651\u0628 \u0623\u0646 \u064a\u0643\u0648\u0646 \u0627\u0644\u0646\u0638\u0627\u0645 \u0645\u0641\u0639\u0651\u0644\u064b\u0627 \u0639\u0644\u0649 \u0645\u062d\u0631\u0643 PostgreSQL. " +
                    "\u0627\u062d\u0641\u0638 \u0625\u0639\u062f\u0627\u062f PostgreSQL \u0645\u0646 \u0634\u0627\u0634\u0629 \u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u062b\u0645 \u0623\u0639\u0650\u062f \u062a\u0634\u063a\u064a\u0644 \u0627\u0644\u0628\u0631\u0646\u0627\u0645\u062c \u0623\u0648\u0644\u064b\u0627.");
            }
            DatabaseConfiguration configuration = DatabaseConfigurationStore.Load();
            if (configuration == null || !configuration.IsPostgreSql)
            {
                throw new BusinessException("\u0627\u0644\u0625\u0639\u062f\u0627\u062f \u0627\u0644\u0645\u062d\u0641\u0648\u0638 \u0644\u0642\u0627\u0639\u062f\u0629 PostgreSQL \u0645\u0641\u0642\u0648\u062f \u0623\u0648 \u063a\u064a\u0631 \u0635\u0627\u0644\u062d.");
            }
            PostgreSqlDatabaseProvider provider = new PostgreSqlDatabaseProvider(configuration);
            if (!provider.IsInitialized())
            {
                throw new BusinessException("\u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a PostgreSQL \u063a\u064a\u0631 \u0645\u0647\u064a\u0651\u0623\u0629 \u0628\u0639\u062f. " +
                    "\u0646\u0641\u0651\u0630 \u062a\u0647\u064a\u0626\u0629 \u0627\u0644\u0642\u0627\u0639\u062f\u0629 \u0623\u0648\u0644\u064b\u0627 \u0645\u0646 \u0634\u0627\u0634\u0629 \u0625\u0639\u062f\u0627\u062f \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a.");
            }

            progress("\u0641\u062d\u0635 \u0627\u0644\u062c\u062f\u0627\u0648\u0644 \u0627\u0644\u0647\u062f\u0641 \u2014 \u064a\u064f\u0631\u0641\u0636 \u0627\u0644\u0646\u0642\u0644 \u0625\u0630\u0627 \u0648\u062c\u062f \u062c\u062f\u0648\u0644 \u063a\u064a\u0631 \u0641\u0627\u0631\u063a ...");
            List<string> nonEmpty = ListNonEmptyTargetTables(provider);
            if (nonEmpty.Count > 0)
            {
                throw new BusinessException("\u0631\u0641\u0636 \u0627\u0644\u0646\u0642\u0644: \u0647\u0646\u0627\u0643 \u062c\u062f\u0627\u0648\u0644 \u0647\u062f\u0641 \u063a\u064a\u0631 \u0641\u0627\u0631\u063a\u0629 \u0648\u0644\u0646 \u064a\u062a\u0645 \u0625\u0646\u0634\u0627\u0621 \u0623\u064a \u062a\u062f\u0645\u064a\u0631 \u0623\u0648 \u0625\u0646\u0634\u0627\u0621 \u0645\u0632\u0627\u064a\u062c\u0629 \u0628\u064a\u0627\u0646\u0627\u062a: "
                    + string.Join(", ", nonEmpty.ToArray())
                    + ". \u0625\u0646 \u0643\u0646\u062a \u062a\u0631\u064a\u062f \u0627\u0644\u0628\u062f\u0621 \u0645\u0646 \u0642\u0627\u0639\u062f\u0629 \u0641\u0627\u0631\u063a\u0629 \u0625\u0646\u0634\u0626 \u0642\u0627\u0639\u062f\u0629 \u062c\u062f\u064a\u062f\u0629 \u0648\u0647\u064a\u0651\u0626\u0647\u0627 \u0623\u0648\u0644\u064b\u0627.");
            }

            progress("\u0625\u0646\u0634\u0627\u0621 \u0646\u0633\u062e\u0629 \u0623\u0645\u0627\u0646 PreTransfer \u0644\u0644\u0645\u0635\u062f\u0631 ...");
            DataTransferReport report = new DataTransferReport();
            report.PreTransferBackupPath = CreatePreTransferBackup(mdbPath);

            using (AccessTransferSource source = new AccessTransferSource(mdbPath))
            using (DbConnection connection = provider.CreateOpenConnection())
            {
                HashSet<string> existing = ReadExistingTables(connection);
                foreach (string table in TransferOrder)
                {
                    progress("\u0646\u0642\u0644 \u0627\u0644\u062c\u062f\u0648\u0644 " + table + " ...");
                    TableTransferResult result = TransferTable(source, connection, existing, table);
                    report.Tables.Add(result);
                    if (result.Error != null)
                    {
                        progress("\u062a\u0648\u0642\u0641 \u0627\u0644\u0646\u0642\u0644 \u0639\u0646\u062f \u062c\u062f\u0648\u0644 " + table + ".");
                        break;
                    }
                }
            }

            if (report.Success)
            {
                AuditBLL.Log("DataTransfer.AccessToPostgreSql", "BackupLogs",
                    report.Tables.Count.ToString(CultureInfo.InvariantCulture), null,
                    "Rows=" + report.TotalRowsInserted.ToString(CultureInfo.InvariantCulture)
                    + " Backup=" + report.PreTransferBackupPath);
                Logger.LogInfo("DataTransferBLL.TransferAccessToPostgreSql",
                    "transferred " + report.TotalRowsInserted + " rows into PostgreSQL (source: " + mdbPath + ")");
            }
            else
            {
                Logger.LogError(new InvalidOperationException("DataTransfer failed"),
                    "DataTransferBLL.TransferAccessToPostgreSql");
            }
            return report;
        }

        private static List<string> ListNonEmptyTargetTables(PostgreSqlDatabaseProvider provider)
        {
            List<string> nonEmpty = new List<string>();
            using (DbConnection connection = provider.CreateOpenConnection())
            {
                HashSet<string> existing = ReadExistingTables(connection);
                foreach (string table in TransferOrder)
                {
                    if (!existing.Contains(table.ToLowerInvariant()))
                    {
                        continue;
                    }
                    if (CountRows(connection, table) > 0)
                    {
                        nonEmpty.Add(table);
                    }
                }
            }
            return nonEmpty;
        }

        private static HashSet<string> ReadExistingTables(DbConnection connection)
        {
            HashSet<string> existing = new HashSet<string>(StringComparer.Ordinal);
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT table_name FROM information_schema.tables WHERE table_schema = current_schema()";
                using (DbDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        existing.Add(reader.GetString(0));
                    }
                }
            }
            return existing;
        }

        private static long CountRows(DbConnection connection, string tableName)
        {
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT COUNT(*) FROM " + tableName;
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }

        private static TableTransferResult TransferTable(AccessTransferSource source, DbConnection connection,
            HashSet<string> existingTargetTables, string tableName)
        {
            TableTransferResult result = new TableTransferResult();
            result.TableName = tableName;
            if (!source.TableExists(tableName))
            {
                result.MissingInSource = true;
                return result;
            }
            DataTable table = source.ReadTable(tableName);
            result.RowsRead = table.Rows.Count;

            DbTransaction transaction = connection.BeginTransaction();
            try
            {
                if (CountRowsInTransaction(connection, transaction, tableName) > 0)
                {
                    transaction.Rollback();
                    result.Error = "\u0627\u0644\u062c\u062f\u0648\u0644 \u0627\u0644\u0647\u062f\u0641 \u0644\u064a\u0633 \u0641\u0627\u0631\u063a\u064b\u0627 (\u0643\u0627\u0646 \u0641\u0627\u0631\u063a\u064b\u0627 \u0639\u0646\u062f \u0627\u0644\u0641\u062d\u0635) \u2014 \u062a\u0645 \u0627\u0644\u062a\u0631\u0627\u062c\u0639 \u0648\u0625\u064a\u0642\u0627\u0641 \u0627\u0644\u0646\u0642\u0644 \u062d\u0645\u0627\u0621\u0629 \u0644\u0644\u0628\u064a\u0627\u0646\u0627\u062a.";
                    return result;
                }
                using (DbCommand command = BuildInsertCommand(connection, transaction, tableName, table.Columns))
                {
                    foreach (DataRow row in table.Rows)
                    {
                        for (int index = 0; index < table.Columns.Count; index++)
                        {
                            command.Parameters[index].Value = row[index] ?? (object)DBNull.Value;
                        }
                        result.RowsInserted += command.ExecuteNonQuery();
                    }
                }
                if (result.RowsInserted != result.RowsRead)
                {
                    transaction.Rollback();
                    result.Error = "\u0639\u062f\u0645 \u062a\u0637\u0627\u0628\u0642 \u0627\u0644\u0623\u0639\u062f\u0627\u062f: \u0642\u0631\u0623 " + result.RowsRead.ToString(CultureInfo.InvariantCulture)
                        + " \u0648\u0625\u062f\u0631\u0627\u062c " + result.RowsInserted.ToString(CultureInfo.InvariantCulture)
                        + " \u2014 \u062a\u0645 \u0627\u0644\u062a\u0631\u0627\u062c\u0639 \u0639\u0646 \u0647\u0630\u0627 \u0627\u0644\u062c\u062f\u0648\u0644 \u0628\u0627\u0643\u062a\u0645\u0627\u0644 \u062d\u0645\u0627\u0621\u0629 \u0644\u0644\u0628\u064a\u0627\u0646\u0627\u062a.";
                    return result;
                }
                transaction.Commit();
            }
            catch (Exception failure)
            {
                try
                {
                    transaction.Rollback();
                }
                catch (Exception rollbackFailure)
                {
                    Logger.LogError(rollbackFailure, "DataTransferBLL.TransferTable.Rollback:" + tableName);
                }
                Logger.LogError(failure, "DataTransferBLL.TransferTable:" + tableName);
                result.Error = failure.Message;
                return result;
            }

            string identityColumn;
            if (result.RowsRead > 0 && IdentityColumns.TryGetValue(tableName, out identityColumn))
            {
                SyncIdentitySequence(connection, tableName, identityColumn);
            }
            return result;
        }

        private static long CountRowsInTransaction(DbConnection connection, DbTransaction transaction, string tableName)
        {
            using (DbCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "SELECT COUNT(*) FROM " + tableName;
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }

        /// <summary>
        /// Unquoted identifiers are deliberate: PostgreSQL folds them to
        /// lowercase, exactly matching the generated (unquoted) schema — the
        /// same folding rule the SQL translator relies on. Values travel as
        /// engine-native parameters created by the provider itself.
        /// </summary>
        private static DbCommand BuildInsertCommand(DbConnection connection, DbTransaction transaction,
            string tableName, DataColumnCollection columns)
        {
            DbCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            StringBuilder names = new StringBuilder();
            StringBuilder markers = new StringBuilder();
            for (int index = 0; index < columns.Count; index++)
            {
                if (index > 0)
                {
                    names.Append(", ");
                    markers.Append(", ");
                }
                names.Append(columns[index].ColumnName);
                string marker = "@p" + index.ToString(CultureInfo.InvariantCulture);
                markers.Append(marker);
                DbParameter parameter = command.CreateParameter();
                parameter.ParameterName = marker;
                command.Parameters.Add(parameter);
            }
            command.CommandText = "INSERT INTO " + tableName + " (" + names.ToString() + ") VALUES ("
                + markers.ToString() + ")";
            return command;
        }

        private static void SyncIdentitySequence(DbConnection connection, string tableName, string identityColumn)
        {
            string table = tableName.ToLowerInvariant();
            string column = identityColumn.ToLowerInvariant();
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT setval(pg_get_serial_sequence('" + table + "', '" + column
                    + "'), COALESCE(MAX(" + column + "), 0) + 1, false) FROM " + table;
                command.ExecuteScalar();
            }
        }

        /// <summary>
        /// Mandatory PreTransfer safety copy of the SOURCE mdb into the backup
        /// folder (retention purges it like any ModernTime_ backup), verified
        /// as an openable Jet database and logged as type "PreTransfer".
        /// </summary>
        private static string CreatePreTransferBackup(string mdbPath)
        {
            string folder = BackupBLL.DefaultBackupFolder();
            string targetPath = Path.Combine(folder,
                "ModernTime_PreTransfer_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".mdb");
            File.Copy(mdbPath, targetPath, true);
            string verifyError = BackupBLL.VerifyBackupFile(targetPath);
            if (verifyError != null)
            {
                try { File.Delete(targetPath); }
                catch (Exception cleanupError)
                {
                    // the failed copy is being discarded; a leftover file is logged, not fatal
                    Logger.LogError(cleanupError, "DataTransferBLL.CreatePreTransferBackup.Cleanup");
                }
                throw new BusinessException("\u0641\u0634\u0644 \u0627\u0644\u062a\u062d\u0642\u0642 \u0645\u0646 \u0646\u0633\u062e\u0629 \u0627\u0644\u0623\u0645\u0627\u0646 \u0642\u0628\u0644 \u0627\u0644\u0646\u0642\u0644 \u2014 \u062a\u0645 \u0625\u0644\u063a\u0627\u0621 \u0627\u0644\u0646\u0642\u0644: " + verifyError);
            }
            BackupLog backup = new BackupLog();
            backup.BackupType = "PreTransfer";
            backup.FilePath = targetPath;
            backup.FileSize = (int)Math.Min(new FileInfo(targetPath).Length, int.MaxValue);
            backup.CreatedAt = DateTime.Now;
            backup.CreatedBy = AppContext.CurrentUser != null ? (int?)AppContext.CurrentUser.UserId : null;
            backup.Status = "Completed";
            BackupDAL.Insert(backup);
            AuditBLL.Log("DataTransfer.PreTransferBackup", "BackupLogs", "PreTransfer", null, targetPath);
            Logger.LogInfo("DataTransferBLL.CreatePreTransferBackup", targetPath);
            return targetPath;
        }
    }
}
