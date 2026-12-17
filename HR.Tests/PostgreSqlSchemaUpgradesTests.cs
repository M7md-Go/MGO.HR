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
            // core tables the columns live in
            state.Tables.Add("overtime");
            state.Tables.Add("missions");
            state.Tables.Add("leaverequests");
            state.Columns.Add("overtime.createdat");
            state.Columns.Add("missions.createdby");
            // LV phase 2: the seven leave-service tables and their indexes
            state.Tables.Add("leaveledger");
            state.Tables.Add("sickcycles");
            state.Tables.Add("sickconsumptions");
            state.Tables.Add("parttimeperiods");
            state.Tables.Add("leavepermissions");
            state.Tables.Add("leaveearlyreturns");
            state.Tables.Add("leavepolicyversions");
            state.Indexes.Add("ix_levledger_emp");
            state.Indexes.Add("ix_levledger_leave");
            state.Indexes.Add("ix_sickcycle_emp");
            state.Indexes.Add("ix_sickcons_cycle");
            state.Indexes.Add("ix_parttime_emp");
            state.Indexes.Add("ix_levperm_empdate");
            state.Indexes.Add("ix_earlyret_leave");
            // LV phase 2: Posted-workflow columns on leave requests
            state.Columns.Add("leaverequests.postedat");
            state.Columns.Add("leaverequests.postedby");
            state.Columns.Add("leaverequests.policysnapshot");
            state.SettingKeys.Add("Att.MaxAllowedLatePerIncident");
            state.SettingKeys.Add("Att.MonthlyLateAllowanceMin");
            state.SettingKeys.Add("Fp.ManualEntryEnabled");
            state.SettingKeys.Add("Fp.ManualEntryMaxDaysBack");
            // the two system keys plus the seven LV-phase-2 leave keys
            state.PermissionKeys.Add("Fingerprint.ManualEntry");
            state.PermissionKeys.Add("System.MonthLock");
            state.PermissionKeys.Add("Leave.Post");
            state.PermissionKeys.Add("Leaves.Adjust");
            state.PermissionKeys.Add("Leaves.Permissions");
            state.PermissionKeys.Add("Leaves.PermissionsExceed");
            state.PermissionKeys.Add("Leaves.PartTime");
            state.PermissionKeys.Add("Leaves.EarlyReturn");
            state.PermissionKeys.Add("Leaves.Policy");
            // ENT2: rotation templates as dedicated tables + the manage permission
            state.Tables.Add("rotationtemplates");
            state.Tables.Add("rotationtemplateitems");
            state.Indexes.Add("ix_rotitems_template");
            state.PermissionKeys.Add("Schedule.RotationManage");
            return state;
        }

        private static void TestPlanEmptyOnCurrentState()
        {
            List<string> plan = PostgreSqlSchemaUpgrades.BuildUpgradePlan(CurrentState());
            Check.Equal(0, plan.Count, "current state needs no upgrade statements");
        }

        private static void TestLegacyStateFullPlan()
        {
            // A legacy database has the two upgraded core tables (IsInitialized
            // only checks the core ones, so a missing leave schema means the
            // full script runs instead) but none of the columns/seeds added
            // afterwards. The plan must cover every seed: 9 CREATE TABLE +
            // 8 CREATE INDEX + 2 ALTER TABLE + 4 AppSettings + 10 Permissions
            // (ENT2 adds rotationtemplates + rotationtemplateitems + one index
            // + the Schedule.RotationManage permission).
            PostgreSqlSchemaUpgrades.UpgradeState legacy = new PostgreSqlSchemaUpgrades.UpgradeState();
            legacy.Tables.Add("overtime");
            legacy.Tables.Add("missions");
            List<string> plan = PostgreSqlSchemaUpgrades.BuildUpgradePlan(legacy);
            Check.Equal(33, plan.Count,
                "9 tables + 8 indexes + 2 columns + 4 settings + 10 permissions");

            List<string> creates = plan.Where(s => s.StartsWith("CREATE TABLE IF NOT EXISTS", StringComparison.Ordinal)).ToList();
            Check.Equal(9, creates.Count, "nine additive tables (seven leave-service + two ENT2 rotation-template tables)");
            List<string> indexCreates = plan.Where(s => s.StartsWith("CREATE INDEX IF NOT EXISTS", StringComparison.Ordinal)).ToList();
            Check.Equal(8, indexCreates.Count, "eight additive indexes for the new tables (incl. ENT2 ix_rotitems_template)");

            List<string> alters = plan.Where(s => s.StartsWith("ALTER TABLE", StringComparison.Ordinal)).ToList();
            Check.Equal(2, alters.Count, "two ALTER TABLE statements (leaverequests columns only apply when that table exists)");
            Check.True(alters.Contains("ALTER TABLE overtime ADD COLUMN createdat TIMESTAMP(0)"),
                "Overtime.CreatedAt emitted with lowercase unquoted identifiers matching the catalog");
            Check.True(alters.Contains("ALTER TABLE missions ADD COLUMN createdby INTEGER"),
                "Missions.CreatedBy emitted with lowercase unquoted identifiers matching the catalog");

            List<string> inserts = plan.Where(s => s.StartsWith("INSERT INTO", StringComparison.Ordinal)).ToList();
            Check.Equal(14, inserts.Count, "four AppSettings seeds + ten Permissions seeds");
            Check.True(inserts.All(s => s.Contains("WHERE NOT EXISTS")),
                "every INSERT is guarded so a re-run can never duplicate a row");
            Check.True(inserts.Count(s => s.Contains("INSERT INTO AppSettings")) == 4, "four AppSettings seeds");
            Check.True(inserts.Count(s => s.Contains("INSERT INTO Permissions")) == 10, "ten Permissions seeds");
            Check.True(inserts.Any(s => s.Contains("'Fingerprint.ManualEntry'")),
                "the manual-entry permission seed is present");
            Check.True(inserts.Any(s => s.Contains("'System.MonthLock'")),
                "the month-lock permission seed is present");
            Check.True(inserts.Any(s => s.Contains("'Schedule.RotationManage'")),
                "the ENT2 rotation-template permission seed is present");
            Check.True(inserts.Any(s => s.Contains("'Att.MonthlyLateAllowanceMin'")),
                "the monthly late allowance seed is present");
            Check.True(inserts.Any(s => s.Contains("'Leave.Post'"))
                && inserts.Any(s => s.Contains("'Leaves.Adjust'"))
                && inserts.Any(s => s.Contains("'Leaves.Permissions'"))
                && inserts.Any(s => s.Contains("'Leaves.PermissionsExceed'"))
                && inserts.Any(s => s.Contains("'Leaves.PartTime'"))
                && inserts.Any(s => s.Contains("'Leaves.EarlyReturn'"))
                && inserts.Any(s => s.Contains("'Leaves.Policy'")),
                "the seven LV-phase-2 leave permission seeds are present");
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
                if (statement.StartsWith("CREATE TABLE IF NOT EXISTS", StringComparison.Ordinal))
                {
                    after.Tables.Add(TokenAfterKeyword(statement, "IF NOT EXISTS "));
                }
                else if (statement.StartsWith("CREATE INDEX IF NOT EXISTS", StringComparison.Ordinal))
                {
                    after.Indexes.Add(TokenAfterKeyword(statement, "IF NOT EXISTS "));
                }
                else if (statement.StartsWith("ALTER TABLE", StringComparison.Ordinal))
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
            Check.True(after.Tables.Contains("leaveledger") && after.Tables.Contains("sickcycles")
                && after.Tables.Contains("sickconsumptions") && after.Tables.Contains("parttimeperiods")
                && after.Tables.Contains("leavepermissions") && after.Tables.Contains("leaveearlyreturns")
                && after.Tables.Contains("leavepolicyversions"),
                "simulated apply registered the seven LV-phase-2 tables from the CREATE TABLE statements");
            Check.True(after.Indexes.Contains("ix_levledger_emp") && after.Indexes.Contains("ix_levledger_leave")
                && after.Indexes.Contains("ix_sickcycle_emp") && after.Indexes.Contains("ix_sickcons_cycle")
                && after.Indexes.Contains("ix_parttime_emp") && after.Indexes.Contains("ix_levperm_empdate")
                && after.Indexes.Contains("ix_earlyret_leave"),
                "simulated apply registered the seven LV-phase-2 indexes from the CREATE INDEX statements");
            Check.True(after.Tables.Contains("rotationtemplates") && after.Tables.Contains("rotationtemplateitems")
                && after.Indexes.Contains("ix_rotitems_template"),
                "simulated apply registered the ENT2 rotation-template tables and index");
            Check.True(after.Columns.Contains("overtime.createdat")
                && after.Columns.Contains("missions.createdby"),
                "simulated apply registered the added columns");
            Check.Equal(4, after.SettingKeys.Count, "four setting seeds applied");
            Check.True(after.SettingKeys.Contains("Att.MaxAllowedLatePerIncident")
                && after.SettingKeys.Contains("Att.MonthlyLateAllowanceMin")
                && after.SettingKeys.Contains("Fp.ManualEntryEnabled")
                && after.SettingKeys.Contains("Fp.ManualEntryMaxDaysBack"),
                "the setting seed keys were extracted from the guarded INSERTs");
            Check.True(after.PermissionKeys.Contains("Fingerprint.ManualEntry"),
                "the permission seed key was extracted from the guarded INSERT");
            Check.Equal(10, after.PermissionKeys.Count, "ten permission seeds applied");
            Check.True(after.PermissionKeys.Contains("Leave.Post")
                && after.PermissionKeys.Contains("Leaves.Policy"),
                "the LV-phase-2 permission keys were extracted from the guarded INSERTs");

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

        private static string TokenAfterKeyword(string statement, string marker)
        {
            int start = statement.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
            string rest = statement.Substring(start);
            int end = rest.IndexOf(' ');
            return end < 0 ? rest : rest.Substring(0, end);
        }
    }
}
