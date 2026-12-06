using System;
using System.Collections.Generic;
using System.Data.Common;

namespace HR.DAL
{
    /// <summary>
    /// Idempotent in-place upgrade for existing PostgreSQL databases, the PG
    /// counterpart of DbInitializer.ApplySchemaUpgrades (Access). The schema
    /// script runs only when the core tables are missing, so columns/settings/
    /// permissions added to PostgreSQL_Schema.sql after a database was created
    /// never reached it (the v2.1.5 field fix documented the gap). This class
    /// converges any older PG database to the current seed state: additive-only
    /// (ADD COLUMN / guarded INSERT), never touches existing data, and runs at
    /// every PostgreSQL bootstrap. The seed list is the verified git delta of
    /// Database/PostgreSQL_Schema.sql since the M1 baseline (e17cf2f).
    /// </summary>
    public static class PostgreSqlSchemaUpgrades
    {
        private static readonly string[][] ColumnSeeds = new string[][]
        {
            new string[] { "Overtime", "CreatedAt", "TIMESTAMP(0)" },
            new string[] { "Missions", "CreatedBy", "INTEGER" }
        };

        private static readonly string[][] SettingSeeds = new string[][]
        {
            new string[] { "Att.MaxAllowedLatePerIncident", "60",
                "\u062d\u062f \u0627\u0644\u062a\u0623\u062e\u064a\u0631 \u0644\u0644\u062d\u0627\u0644\u0629 \u0627\u0644\u0648\u0627\u062d\u062f\u0629 \u0628\u0627\u0644\u062f\u0642\u0627\u0626\u0642 \u2014 \u0645\u0627 \u0641\u0648\u0642\u0647 \u062a\u0623\u062e\u064a\u0631 \u064a\u0633\u062a\u0648\u062c\u0628 \u062a\u0633\u0648\u064a\u0629 \u0648\u0625\u062d\u0627\u0644\u0629 \u0644\u0644\u0634\u0626\u0648\u0646 \u0627\u0644\u0642\u0627\u0646\u0648\u0646\u064a\u0629 \u0648\u0644\u0627 \u064a\u064f\u062d\u062a\u0633\u0628 \u0636\u0645\u0646 \u0627\u0644\u0633\u0642\u0641 \u0627\u0644\u0634\u0647\u0631\u064a" },
            new string[] { "Att.MonthlyLateAllowanceMin", "360",
                "\u0633\u0642\u0641 \u062f\u0642\u0627\u0626\u0642 \u0627\u0644\u062a\u0623\u062e\u064a\u0631 \u0627\u0644\u0645\u0633\u0645\u0648\u062d\u0629 \u0634\u0647\u0631\u064a\u064b\u0627 \u0644\u0643\u0644 \u0645\u0648\u0638\u0641 \u2014 \u0627\u0644\u062a\u062c\u0627\u0648\u0632 \u064a\u0633\u062a\u0648\u062c\u0628 \u0645\u062c\u0627\u0632\u0627\u0629 (0 = \u062a\u0639\u0637\u064a\u0644 \u0627\u0644\u0641\u062d\u0635)" },
            new string[] { "Fp.ManualEntryEnabled", "1",
                "\u062a\u0634\u063a\u064a\u0644 \u0627\u0644\u0625\u062f\u062e\u0627\u0644 \u0627\u0644\u064a\u062f\u0648\u064a \u0644\u0644\u0628\u0635\u0645\u0627\u062a \u0628\u0642\u0631\u0627\u0631 \u0645\u0639\u062a\u0645\u062f (1 = \u0645\u0641\u0639\u0644\u060c 0 = \u0645\u0639\u0637\u0644)" },
            new string[] { "Fp.ManualEntryMaxDaysBack", "7",
                "\u0623\u0642\u0635\u0649 \u0639\u0645\u0642 \u0632\u0645\u0646\u064a \u0644\u0644\u0625\u062f\u062e\u0627\u0644 \u0627\u0644\u064a\u062f\u0648\u064a \u0628\u0627\u0644\u0623\u064a\u0627\u0645 \u0625\u0644\u0649 \u0627\u0644\u062e\u0644\u0641 \u0645\u0646 \u0627\u0644\u064a\u0648\u0645 \u2014 \u062d\u0645\u0627\u064a\u0629 \u0644\u0644\u0628\u0635\u0645\u0627\u062a \u0627\u0644\u062e\u0627\u0645 \u0645\u0646 \u0627\u0644\u0639\u0628\u062b (0 = \u0628\u0644\u0627 \u062d\u062f)" },
            new string[] { "Sec.LicenseExpiry", "",
                "\u062a\u0627\u0631\u064a\u062e \u0627\u0646\u062a\u0647\u0627\u0621 \u062a\u0631\u062e\u064a\u0635 \u0627\u0644\u0646\u0638\u0627\u0645 \u0628\u0635\u064a\u063a\u0629 yyyy-MM-dd \u062d\u0633\u0628 \u0627\u0644\u0627\u062a\u0641\u0627\u0642 \u2014 \u0641\u0627\u0631\u063a = \u063a\u064a\u0631 \u0645\u062d\u062f\u0648\u062f\u061b \u0628\u0639\u062f \u0627\u0644\u062a\u0627\u0631\u064a\u062e \u064a\u064f\u0645\u0646\u0639 \u062a\u0633\u062c\u064a\u0644 \u0627\u0644\u062f\u062e\u0648\u0644 (\u064a\u064f\u062f\u0627\u0631 \u0645\u0646 \u0634\u0627\u0634\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0642\u0628\u0644 \u0627\u0644\u0627\u0646\u062a\u0647\u0627\u0621)" }
        };

        private static readonly string[][] PermissionSeeds = new string[][]
        {
            new string[] { "System.MonthLock",
                "\u0627\u0644\u0646\u0638\u0627\u0645: \u0642\u0641\u0644/\u0641\u062a\u062d \u0627\u0644\u0623\u0634\u0647\u0631 \u2014 \u0645\u0646\u0639 \u0627\u0644\u0625\u0636\u0627\u0641\u0629 \u0648\u0627\u0644\u062a\u0639\u062f\u064a\u0644 \u0639\u0644\u0649 \u0628\u064a\u0627\u0646\u0627\u062a \u0627\u0644\u0634\u0647\u0631 \u0627\u0644\u0645\u0642\u0641\u0644" },
            new string[] { "Fingerprint.ManualEntry",
                "\u0627\u0644\u0628\u0635\u0645\u0627\u062a: \u0625\u062f\u062e\u0627\u0644 \u0628\u0635\u0645\u0629 \u064a\u062f\u0648\u064a\u064b\u0627 \u0628\u0642\u0631\u0627\u0631 \u0645\u0639\u062a\u0645\u062f \u2014 \u062a\u064f\u062d\u062a\u0633\u0628 \u0641\u064a \u0627\u0644\u0645\u062d\u0631\u0643 \u0648\u062a\u064f\u0648\u0633\u064e\u0645 \u0643\u0645\u0635\u062f\u0631 \u064a\u062f\u0648\u064a" }
        };

        /// <summary>Applies every missing upgrade inside one transaction; never throws for "already exists" reasons.</summary>
        public static void Apply(PostgreSqlDatabaseProvider provider)
        {
            if (provider == null)
            {
                throw new ArgumentNullException("provider");
            }
            using (DbConnection connection = provider.CreateOpenConnection())
            {
                UpgradeState state = ProbeState(connection);
                List<string> plan = BuildUpgradePlan(state);
                if (plan.Count == 0)
                {
                    return;
                }
                using (DbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        foreach (string statement in plan)
                        {
                            using (DbCommand command = connection.CreateCommand())
                            {
                                command.Transaction = transaction;
                                command.CommandText = statement;
                                command.ExecuteNonQuery();
                            }
                        }
                        transaction.Commit();
                    }
                    catch (Exception)
                    {
                        try
                        {
                            transaction.Rollback();
                        }
                        catch (Exception)
                        {
                        }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Pure decision core (unit-tested): returns the ordered SQL statements
        /// that converge the probed state to the current seed set. Identifiers
        /// are emitted unquoted so they fold to the lowercase catalog names the
        /// generated schema uses (same folding rule as the M8 translator).
        /// </summary>
        public static List<string> BuildUpgradePlan(UpgradeState state)
        {
            List<string> plan = new List<string>();
            foreach (string[] column in ColumnSeeds)
            {
                if (state.Tables.Contains(column[0].ToLowerInvariant())
                    && !state.Columns.Contains(ColumnKey(column[0], column[1])))
                {
                    plan.Add("ALTER TABLE " + column[0].ToLowerInvariant()
                        + " ADD COLUMN " + column[1].ToLowerInvariant()
                        + " " + column[2]);
                }
            }
            foreach (string[] setting in SettingSeeds)
            {
                if (!state.SettingKeys.Contains(setting[0]))
                {
                    plan.Add("INSERT INTO AppSettings (SettingKey, SettingValue, SettingDesc, UpdatedAt) SELECT "
                        + Quote(setting[0]) + ", " + Quote(setting[1]) + ", " + Quote(setting[2])
                        + ", now() WHERE NOT EXISTS (SELECT 1 FROM AppSettings WHERE SettingKey = "
                        + Quote(setting[0]) + ")");
                }
            }
            foreach (string[] permission in PermissionSeeds)
            {
                if (!state.PermissionKeys.Contains(permission[0]))
                {
                    plan.Add("INSERT INTO Permissions (PermissionKey, DescriptionAr) SELECT "
                        + Quote(permission[0]) + ", " + Quote(permission[1])
                        + " WHERE NOT EXISTS (SELECT 1 FROM Permissions WHERE PermissionKey = "
                        + Quote(permission[0]) + ")");
                }
            }
            return plan;
        }

        public class UpgradeState
        {
            public HashSet<string> Tables = new HashSet<string>();
            public HashSet<string> Columns = new HashSet<string>();
            public HashSet<string> SettingKeys = new HashSet<string>();
            public HashSet<string> PermissionKeys = new HashSet<string>();
        }

        private static UpgradeState ProbeState(DbConnection connection)
        {
            UpgradeState state = new UpgradeState();
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT lower(table_name) FROM information_schema.tables "
                    + "WHERE table_schema = current_schema()";
                using (DbDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        state.Tables.Add(reader.GetString(0));
                    }
                }
            }
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT lower(table_name) || '.' || lower(column_name) FROM information_schema.columns "
                    + "WHERE table_schema = current_schema()";
                using (DbDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        state.Columns.Add(reader.GetString(0));
                    }
                }
            }
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT SettingKey FROM AppSettings";
                using (DbDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        state.SettingKeys.Add(reader.GetString(0));
                    }
                }
            }
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT PermissionKey FROM Permissions";
                using (DbDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        state.PermissionKeys.Add(reader.GetString(0));
                    }
                }
            }
            return state;
        }

        private static string ColumnKey(string tableName, string columnName)
        {
            return tableName.ToLowerInvariant() + "." + columnName.ToLowerInvariant();
        }

        private static string Quote(string value)
        {
            return "'" + (value == null ? string.Empty : value.Replace("'", "''")) + "'";
        }
    }
}
