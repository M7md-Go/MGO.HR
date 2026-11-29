using System;
using System.Collections.Generic;
using System.IO;
using HR.BLL;
using HR.DAL;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for M5: PostgreSQL backup through pg_dump/pg_restore and the
    /// Access → PostgreSQL data-transfer tool. Pure logic only (no server, no
    /// tools): argument builders, tool-location contract, transfer-order map
    /// validity and report aggregation — the process runs are exercised on a
    /// real machine (documented boundary).
    /// </summary>
    internal static class DataTransferTests
    {
        public static void RunAll()
        {
            TestRunner.Run("DB37: pg_dump argument builder is complete and password-free", TestDumpArguments);
            TestRunner.Run("DB38: pg_restore argument builder is complete and password-free", TestRestoreArguments);
            TestRunner.Run("DB39: transfer order map is FK-valid and identity-synced", TestTransferOrder);
            TestRunner.Run("DB40: transfer report aggregates and summarises correctly", TestReportAggregation);
        }

        private static DatabaseConfiguration PostgreSqlConfiguration()
        {
            DatabaseConfiguration configuration = new DatabaseConfiguration();
            configuration.Engine = DatabaseEngine.PostgreSqlNetwork;
            configuration.Host = "db-server";
            configuration.Port = 5433;
            configuration.DatabaseName = "moderntime";
            configuration.Username = "moderntime_app";
            configuration.EncryptedPassword = ProtectedConfig.Protect("Vault#2024");
            configuration.SslMode = "Prefer";
            configuration.TimeoutSeconds = 15;
            return configuration;
        }

        private static void TestDumpArguments()
        {
            string[] arguments = PostgreSqlBackupRunner.BuildDumpArguments(PostgreSqlConfiguration(),
                Path.Combine(Path.GetTempPath(), "ModernTime_20260101_120000.dump"));

            bool hasFormat = false, hasFile = false, hasHost = false, hasPort = false,
                hasUser = false, hasDb = false;
            foreach (string argument in arguments)
            {
                if (argument == "--format=custom") { hasFormat = true; }
                if (argument.StartsWith("--file=", StringComparison.Ordinal)) { hasFile = true; }
                if (argument == "--host=db-server") { hasHost = true; }
                if (argument == "--port=5433") { hasPort = true; }
                if (argument == "--username=moderntime_app") { hasUser = true; }
                if (argument == "--dbname=moderntime") { hasDb = true; }
            }
            Check.True(hasFormat && hasFile && hasHost && hasPort && hasUser && hasDb,
                "dump arguments carry format, file, host, port, username and dbname");

            bool defaultPortUsed = false;
            foreach (string argument in PostgreSqlBackupRunner.BuildDumpArguments(
                WithDefaultPort(PostgreSqlConfiguration()), "x.dump"))
            {
                if (argument == "--port=5432") { defaultPortUsed = true; }
            }
            Check.True(defaultPortUsed, "port 0 falls back to the PostgreSQL default 5432");

            AssertNoPassword(arguments, "Vault#2024");

            string located = PostgreSqlBackupRunner.LocateTool("pg_dump.exe");
            Check.True(located == null || File.Exists(located),
                "tool location returns null or an existing path (never a made-up path)");
        }

        private static void TestRestoreArguments()
        {
            string[] arguments = PostgreSqlBackupRunner.BuildRestoreArguments(PostgreSqlConfiguration(),
                Path.Combine(Path.GetTempPath(), "ModernTime_20260101_120000.dump"));

            bool hasClean = false, hasIfExists = false, hasDb = false, hasFile = false;
            foreach (string argument in arguments)
            {
                if (argument == "--clean") { hasClean = true; }
                if (argument == "--if-exists") { hasIfExists = true; }
                if (argument == "--dbname=moderntime") { hasDb = true; }
                if (argument.EndsWith(".dump", StringComparison.Ordinal)) { hasFile = true; }
            }
            Check.True(hasClean && hasIfExists && hasDb && hasFile,
                "restore arguments clean-if-exists the target database from the archive file");

            AssertNoPassword(arguments, "Vault#2024");
        }

        private static void TestTransferOrder()
        {
            List<string> seen = new List<string>();
            foreach (string table in DataTransferBLL.TransferOrder)
            {
                Check.True(!seen.Contains(table), "transfer order has no duplicate table: " + table);
                seen.Add(table);
            }

            Check.True(Array.IndexOf(DataTransferBLL.TransferOrder, "SchemaVersion") < 0,
                "SchemaVersion (PostgreSQL-internal) is never transferred");

            foreach (string table in DataTransferBLL.TransferOrder)
            {
                string identityColumn;
                bool mapped = DataTransferBLL.IdentityColumns.TryGetValue(table, out identityColumn);
                if (table == "AppSettings")
                {
                    Check.True(!mapped, "AppSettings keeps its natural key and needs no identity sync");
                }
                else
                {
                    Check.True(mapped && !string.IsNullOrWhiteSpace(identityColumn),
                        "identity table has a sync column: " + table);
                }
            }
            Check.True(DataTransferBLL.IdentityColumns.Count == DataTransferBLL.TransferOrder.Length - 1,
                "identity map covers every transferred table except AppSettings");

            AssertParentBeforeChild("Companies", "Employees");
            AssertParentBeforeChild("Roles", "Users");
            AssertParentBeforeChild("Shifts", "ScheduleDetails");
            AssertParentBeforeChild("MonthlySchedules", "ScheduleDetails");
            AssertParentBeforeChild("Employees", "Attendance");
            AssertParentBeforeChild("LeaveTypes", "LeaveRequests");
            AssertParentBeforeChild("Permissions", "RolePermissions");
            AssertParentBeforeChild("ScheduleChangeRequests", "ScheduleChangeItems");
        }

        private static void TestReportAggregation()
        {
            DataTransferReport report = new DataTransferReport();
            report.PreTransferBackupPath = @"C:\Backups\ModernTime_PreTransfer_x.mdb";
            report.Tables.Add(Table("Companies", 3, 3, null));
            report.Tables.Add(Table("Branches", 0, 0, null));
            report.Tables.Add(Missing("ArchiveLogs"));
            report.Tables.Add(Table("Attendance", 900, 899,
                "عدم تطابق الأعداد: قرأ 900 وإدراج 899"));

            Check.True(!report.Success, "one failed table fails the whole report");
            Check.Equal(4, report.Tables.Count, "report keeps every attempted table");
            Check.Equal(903, report.TotalRowsRead, "rows read aggregate across tables");
            Check.Equal(902, report.TotalRowsInserted, "rows inserted aggregate across tables");
            Check.Equal(1, report.FailedTableCount, "failed tables are counted");

            string summary = report.SummaryText();
            Check.True(summary.Contains("ModernTime_PreTransfer_x.mdb"),
                "summary cites the mandatory PreTransfer backup");
            Check.True(summary.Contains("Companies") && summary.Contains("Attendance"),
                "summary lists transferred and failed tables");
            Check.True(summary.Contains("ArchiveLogs"), "summary mentions tables missing in the source");
        }

        private static void AssertParentBeforeChild(string parent, string child)
        {
            Check.True(Array.IndexOf(DataTransferBLL.TransferOrder, parent)
                < Array.IndexOf(DataTransferBLL.TransferOrder, child),
                "FK dependency order: " + parent + " precedes " + child);
        }

        private static TableTransferResult Table(string name, int read, int inserted, string error)
        {
            TableTransferResult result = new TableTransferResult();
            result.TableName = name;
            result.RowsRead = read;
            result.RowsInserted = inserted;
            result.Error = error;
            return result;
        }

        private static TableTransferResult Missing(string name)
        {
            TableTransferResult result = new TableTransferResult();
            result.TableName = name;
            result.MissingInSource = true;
            return result;
        }

        private static DatabaseConfiguration WithDefaultPort(DatabaseConfiguration configuration)
        {
            configuration.Port = 0;
            return configuration;
        }

        private static void AssertNoPassword(string[] arguments, string plain)
        {
            foreach (string argument in arguments)
            {
                Check.True(argument != null && argument.IndexOf(plain, StringComparison.Ordinal) < 0,
                    "no argument ever carries the plain password");
                Check.True(argument.IndexOf("password=", StringComparison.OrdinalIgnoreCase) < 0,
                    "no argument carries a password keyword");
            }
        }
    }
}
