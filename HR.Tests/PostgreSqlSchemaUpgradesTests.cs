using System;
using System.Collections.Generic;
using System.Linq;
using HR.DAL;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the PostgreSQL schema-upgrade path (the PG counterpart of
    /// the Access ApplySchemaUpgrades): the pure decision core BuildUpgradePlan
    /// must converge any legacy database to the current seed set, emit only
    /// additive statements with guarded INSERTs, use lowercase unquoted
    /// identifiers matching the generated schema catalog, and be idempotent.
    /// </summary>
    internal static class PostgreSqlSchemaUpgradesTests
    {
        public static void RunAll()
        {
            TestRunner.Run("DB41: plan is empty on a fully current database state", TestPlanEmptyOnCurrentState);
            TestRunner.Run("DB42: legacy state yields the full additive plan with guarded INSERTs", TestLegacyStateFullPlan);
            TestRunner.Run("DB43: applying the plan then re-planning is idempotent", TestIdempotentReplan);
        }

        private static PostgreSqlSchemaUpgrades.UpgradeState CurrentState()
        {
            PostgreSqlSchemaUpgrades.UpgradeState state = new PostgreSqlSchemaUpgrades.UpgradeState();
            state.Tables.Add("overtime");
            state.Tables.Add("missions");
            state.Columns.Add("overtime.createdat");
            state.Columns.Add("missions.createdby");
            state.SettingKeys.Add("Att.MaxAllowedLatePerIncident");
            state.SettingKeys.Add("Att.MonthlyLateAllowanceMin");
            state.SettingKeys.Add("Fp.ManualEntryEnabled");
            state.SettingKeys.Add("Fp.ManualEntryMaxDaysBack");
            state.SettingKeys.Add("Sec.LicenseExpiry");
            state.PermissionKeys.Add("Fingerprint.ManualEntry");
            state.PermissionKeys.Add("System.MonthLock");
            return state;
        }

        private static void TestPlanEmptyOnCurrentState()
        {
            List<string> plan = PostgreSqlSchemaUpgrades.BuildUpgradePlan(CurrentState());
            Check.Equal(0, plan.Count, "current state needs no upgrade statements");
        }

        private static void TestLegacyStateFullPlan()
        {
            // A legacy database has all the tables (IsInitialized only checks
            // the core ones) but none of the columns/seeds added afterwards.
            PostgreSqlSchemaUpgrades.UpgradeState legacy = new PostgreSqlSchemaUpgrades.UpgradeState();
            legacy.Tables.Add("overtime");
            legacy.Tables.Add("missions");
            List<string> plan = PostgreSqlSchemaUpgrades.BuildUpgradePlan(legacy);
            Check.Equal(9, plan.Count, "2 columns + 5 settings + 2 permissions");

            List<string> alters = plan.Where(s => s.StartsWith("ALTER TABLE", StringComparison.Ordinal)).ToList();
            Check.Equal(2, alters.Count, "two ALTER TABLE statements");
            Check.True(alters.Contains("ALTER TABLE overtime ADD COLUMN createdat TIMESTAMP(0)"),
                "Overtime.CreatedAt emitted with lowercase unquoted identifiers matching the catalog");
            Check.True(alters.Contains("ALTER TABLE missions ADD COLUMN createdby INTEGER"),
                "Missions.CreatedBy emitted with lowercase unquoted identifiers matching the catalog");

            List<string> inserts = plan.Where(s => s.StartsWith("INSERT INTO", StringComparison.Ordinal)).ToList();
            Check.Equal(7, inserts.Count, "five AppSettings seeds + two Permissions seeds");
            Check.True(inserts.All(s => s.Contains("WHERE NOT EXISTS")),
                "every INSERT is guarded so a re-run can never duplicate a row");
            Check.True(inserts.Count(s => s.Contains("INSERT INTO AppSettings")) == 5, "five AppSettings seeds");
            Check.True(inserts.Count(s => s.Contains("INSERT INTO Permissions")) == 2, "two Permissions seeds");
            Check.True(inserts.Any(s => s.Contains("'Fingerprint.ManualEntry'")),
                "the manual-entry permission seed is present");
            Check.True(inserts.Any(s => s.Contains("'System.MonthLock'")),
                "the month-lock permission seed is present");
            Check.True(inserts.Any(s => s.Contains("'Att.MonthlyLateAllowanceMin'")),
                "the monthly late allowance seed is present");
        }

        private static void TestIdempotentReplan()
        {
            PostgreSqlSchemaUpgrades.UpgradeState legacy = new PostgreSqlSchemaUpgrades.UpgradeState();
            legacy.Tables.Add("overtime");
            legacy.Tables.Add("missions");
            List<string> plan = PostgreSqlSchemaUpgrades.BuildUpgradePlan(legacy);
            Check.True(plan.Count > 0, "legacy state starts with pending work");

            PostgreSqlSchemaUpgrades.UpgradeState after = new PostgreSqlSchemaUpgrades.UpgradeState();
            foreach (string statement in plan)
            {
                if (statement.StartsWith("ALTER TABLE", StringComparison.Ordinal))
                {
                    string[] parts = statement.Split(new char[] { ' ' }, StringSplitOptions.None);
                    string table = parts[2];
                    string column = parts[5];
                    after.Tables.Add(table);
                    after.Columns.Add(table + "." + column);
                }
                else if (statement.StartsWith("INSERT INTO AppSettings", StringComparison.Ordinal))
                {
                    string key = ExtractGuardedKey(statement, "SettingKey = ");
                    after.SettingKeys.Add(key);
                }
                else if (statement.StartsWith("INSERT INTO Permissions", StringComparison.Ordinal))
                {
                    string key = ExtractGuardedKey(statement, "PermissionKey = ");
                    after.PermissionKeys.Add(key);
                }
            }

            Check.True(after.Tables.Contains("overtime") && after.Tables.Contains("missions"),
                "simulated apply registered the tables the columns live in");
            Check.True(after.Columns.Contains("overtime.createdat")
                && after.Columns.Contains("missions.createdby"),
                "simulated apply registered the added columns");
            Check.Equal(5, after.SettingKeys.Count, "five setting seeds applied");
            Check.True(after.SettingKeys.Contains("Att.MaxAllowedLatePerIncident")
                && after.SettingKeys.Contains("Att.MonthlyLateAllowanceMin")
                && after.SettingKeys.Contains("Fp.ManualEntryEnabled")
                && after.SettingKeys.Contains("Fp.ManualEntryMaxDaysBack")
                && after.SettingKeys.Contains("Sec.LicenseExpiry"),
                "the setting seed keys were extracted from the guarded INSERTs");
            Check.True(after.PermissionKeys.Contains("Fingerprint.ManualEntry"),
                "the permission seed key was extracted from the guarded INSERT");

            Check.Equal(0, PostgreSqlSchemaUpgrades.BuildUpgradePlan(after).Count,
                "no plan remains after the state converges to the seed set");
        }

        private static string ExtractGuardedKey(string statement, string marker)
        {
            int start = statement.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
            int end = statement.IndexOf(')', start);
            string quoted = statement.Substring(start, end - start);
            return quoted.Trim('\'').Replace("''", "'");
        }
    }
}
