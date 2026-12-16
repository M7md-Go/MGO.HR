using System;
using System.Collections.Generic;
using HR.DAL;
using HR.Entities;
using HR.Helpers;
using AppContext = HR.Helpers.AppContext;

namespace HR.BLL
{
    /// <summary>
    /// Orchestrates the database setup workflow (first-run gate and the
    /// settings screen). The UI passes a DatabaseSetupModel and receives
    /// SetupResult values; it never touches HR.DAL types directly. The
    /// password leaves the model as a DPAPI cipher only.
    /// </summary>
    public static class DatabaseSetupBLL
    {
        private const string AuditContext = "Database.EngineSetup";

        public class SetupResult
        {
            public bool Success { get; set; }
            public string Message { get; set; }
        }

        public static bool HasSavedConfiguration()
        {
            return DatabaseProviderFactory.HasSavedConfiguration();
        }

        /// <summary>
        /// Maps the saved configuration to a UI model. The password field is
        /// always blank here: the stored cipher is never exposed to the UI.
        /// </summary>
        public static DatabaseSetupModel LoadSavedConfiguration()
        {
            DatabaseConfiguration configuration = DatabaseConfigurationStore.Load();
            if (configuration == null)
            {
                return null;
            }
            DatabaseSetupModel model = new DatabaseSetupModel();
            model.EngineCode = (int)configuration.Engine;
            model.MdbPath = configuration.MdbPath;
            model.Host = configuration.Host;
            model.Port = configuration.Port;
            model.DatabaseName = configuration.DatabaseName;
            model.Username = configuration.Username;
            model.Password = string.Empty;
            model.SslMode = configuration.SslMode;
            model.TimeoutSeconds = configuration.TimeoutSeconds;
            return model;
        }

        /// <summary>Arabic problem list for the given setup model (empty = valid).</summary>
        public static List<string> Validate(DatabaseSetupModel model)
        {
            if (model == null)
            {
                List<string> missing = new List<string>();
                missing.Add("\u0644\u0627 \u064a\u0648\u062c\u062f \u0646\u0645\u0648\u0630\u062c \u0625\u0639\u062f\u0627\u062f.");
                return missing;
            }
            DatabaseConfiguration configuration;
            return TryToConfiguration(model, out configuration);
        }

        public static SetupResult TestConnection(DatabaseSetupModel model)
        {
            return RunOperation(model, delegate(IDatabaseProvider provider)
            {
                using (System.Data.Common.DbConnection connection = provider.CreateOpenConnection())
                {
                }
                return "\u0646\u062c\u062d \u0627\u062a\u0635\u0627\u0644 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a.";
            });
        }

        public static SetupResult CreateDatabase(DatabaseSetupModel model)
        {
            return RunOperation(model, delegate(IDatabaseProvider provider)
            {
                if (provider.DatabaseExists())
                {
                    return "\u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u0645\u0648\u062c\u0648\u062f\u0629 \u0645\u0633\u0628\u0642\u064b\u0627 \u2014 \u0644\u0645 \u064a\u062a\u0645 \u0625\u0646\u0634\u0627\u0621 \u0623\u064a \u0634\u064a\u0621.";
                }
                provider.CreateDatabase();
                return "\u062a\u0645 \u0625\u0646\u0634\u0627\u0621 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u0628\u0646\u062c\u0627\u062d.";
            });
        }

        public static SetupResult Initialize(DatabaseSetupModel model)
        {
            return RunOperation(model, delegate(IDatabaseProvider provider)
            {
                if (!provider.DatabaseExists())
                {
                    throw new InvalidOperationException(
                        "\u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f\u0629 \u2014 \u0627\u0633\u062a\u062e\u062f\u0645 \u0632\u0631 \u0625\u0646\u0634\u0627\u0621 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u0623\u0648\u0644\u064b\u0627.");
                }
                provider.Initialize();
                provider.EnsureSchemaVersionTable();
                return "\u062a\u0645 \u062a\u0647\u064a\u0626\u0629 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a (\u0627\u0644\u0645\u062e\u0637\u0637 \u0648\u0627\u0644\u0628\u0630\u0648\u0631) \u0628\u0646\u062c\u0627\u062d.";
            });
        }

        /// <summary>
        /// Installation-integrity check for the first-run wizard (item 5.2):
        /// the database must exist, the core schema must be complete
        /// (IsInitialized verifies the provider's CoreTables), and the schema
        /// version ledger must be readable. Read-only except for the
        /// idempotent EnsureSchemaVersionTable inside GetAppliedVersions.
        /// </summary>
        public static SetupResult VerifyInstallation(DatabaseSetupModel model)
        {
            return RunOperation(model, delegate(IDatabaseProvider provider)
            {
                if (!provider.DatabaseExists())
                {
                    throw new InvalidOperationException(
                        "\u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f\u0629 \u2014 \u0627\u0633\u062a\u062e\u062f\u0645 \u0632\u0631 \u0625\u0646\u0634\u0627\u0621 \u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a \u0623\u0648 \u0635\u062d\u0651\u062d \u0627\u0644\u0645\u0633\u0627\u0631 \u0648\u0628\u064a\u0627\u0646\u0627\u062a \u0627\u0644\u0627\u062a\u0635\u0627\u0644.");
                }
                if (!provider.IsInitialized())
                {
                    throw new InvalidOperationException(
                        "\u0627\u0644\u0645\u062e\u0637\u0637 \u0627\u0644\u0623\u0633\u0627\u0633\u064a \u063a\u064a\u0631 \u0645\u0643\u062a\u0645\u0644 \u2014 \u0627\u0633\u062a\u062e\u062f\u0645 \u0632\u0631 \u062a\u0647\u064a\u0626\u0629 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u0623\u0648\u0644\u064b\u0627.");
                }
                int appliedVersions;
                try
                {
                    SchemaMigrationRunner runner = new SchemaMigrationRunner(provider);
                    appliedVersions = runner.GetAppliedVersions().Count;
                }
                catch (Exception versionError)
                {
                    throw new InvalidOperationException(
                        "\u062a\u0639\u0630\u0651\u0631\u062a \u0642\u0631\u0627\u0621\u0629 \u0633\u062c\u0644 \u0625\u0635\u062f\u0627\u0631\u0627\u062a \u0627\u0644\u0645\u062e\u0637\u0637 (SchemaVersion): "
                        + versionError.Message);
                }
                return "\u0627\u0644\u062a\u062b\u0628\u064a\u062a \u0633\u0644\u064a\u0645 \u2014 \u0627\u0644\u062c\u062f\u0627\u0648\u0644 \u0627\u0644\u062c\u0648\u0647\u0631\u064a\u0629 \u0645\u0648\u062c\u0648\u062f\u0629 \u0648\u0633\u062c\u0644 \u0627\u0644\u0625\u0635\u062f\u0627\u0631\u0627\u062a \u064a\u062d\u062a\u0648\u064a "
                    + appliedVersions.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + " \u0625\u0635\u062f\u0627\u0631\u064b\u0627 \u0645\u0633\u062c\u0651\u0644\u064b\u0627.";
            });
        }

        /// <summary>Saves the setup during the first-run gate (no session yet, no permission check).</summary>
        public static SetupResult SaveConfiguration(DatabaseSetupModel model)
        {
            return SaveCore(model, false);
        }

        /// <summary>Saves the setup from the settings screen (admin permission required + audit).</summary>
        public static SetupResult SaveConfigurationForSettings(DatabaseSetupModel model)
        {
            AppContext.RequireAnyPermission(new string[] { "Database.Manage", "Settings.Manage" });
            return SaveCore(model, true);
        }

        public static SetupResult TestConnectionForSettings(DatabaseSetupModel model)
        {
            AppContext.RequireAnyPermission(new string[] { "Database.Manage", "Settings.Manage" });
            return TestConnection(model);
        }

        /// <summary>
        /// First-run bootstrap for PostgreSQL: creates the database when
        /// missing, initializes the schema, and applies pending migrations.
        /// </summary>
        public static SetupResult BootstrapPostgreSql(DatabaseSetupModel model)
        {
            return RunOperation(model, BootstrapProvider);
        }

        /// <summary>
        /// Bootstraps PostgreSQL from the saved configuration directly: the
        /// stored DPAPI cipher is reused as-is, because a model round-trip
        /// loses the password (LoadSavedConfiguration never exposes it).
        /// </summary>
        /// <summary>
        /// Routes the static Db facade to the saved engine (Access keeps the
        /// legacy path; PostgreSQL activates runtime SQL translation). Called
        /// once from the composition root after the first-run setup gate.
        /// </summary>
        public static void ActivateSavedEngine()
        {
            Db.Activate(DatabaseConfigurationStore.Load());
        }

        public static SetupResult BootstrapSavedPostgreSql()
        {
            try
            {
                DatabaseConfiguration configuration = DatabaseConfigurationStore.Load();
                if (configuration == null)
                {
                    throw new InvalidOperationException(
                        "\u0644\u0627 \u064a\u0648\u062c\u062f \u0625\u0639\u062f\u0627\u062f \u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a \u0645\u062d\u0641\u0648\u0638 \u2014 \u0627\u0633\u062a\u062e\u062f\u0645 \u0634\u0627\u0634\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f.");
                }
                List<string> problems = configuration.Validate();
                if (problems.Count > 0)
                {
                    throw new InvalidOperationException(
                        "\u0625\u0639\u062f\u0627\u062f\u0627\u062a \u063a\u064a\u0631 \u0645\u0643\u062a\u0645\u0644\u0629: " + string.Join(" ", problems.ToArray()));
                }
                return Success(BootstrapProvider(DatabaseProviderFactory.Create(configuration)));
            }
            catch (Exception error)
            {
                return Failure(error);
            }
        }

        private static string BootstrapProvider(IDatabaseProvider provider)
        {
            if (!provider.DatabaseExists())
            {
                provider.CreateDatabase();
            }
            if (!provider.IsInitialized())
            {
                provider.Initialize();
            }
            PostgreSqlDatabaseProvider postgreSql = provider as PostgreSqlDatabaseProvider;
            if (postgreSql != null)
            {
                PostgreSqlSchemaUpgrades.Apply(postgreSql);
            }
            provider.EnsureSchemaVersionTable();
            SchemaMigrationRunner runner = new SchemaMigrationRunner(provider);
            runner.ApplyPending(new SchemaMigration[0]);
            return "\u062a\u0645 \u0625\u0639\u062f\u0627\u062f PostgreSQL \u0648\u062a\u0647\u064a\u0626\u062a\u0647 \u0628\u0646\u062c\u0627\u062d.";
        }

        private static SetupResult SaveCore(DatabaseSetupModel model, bool fromSettings)
        {
            try
            {
                DatabaseConfiguration configuration = RequireValidConfiguration(model);
                if (string.IsNullOrEmpty(model.Password))
                {
                    DatabaseConfiguration existing = DatabaseConfigurationStore.Load();
                    if (existing != null && existing.Engine == configuration.Engine
                        && !string.IsNullOrEmpty(existing.EncryptedPassword))
                    {
                        configuration.EncryptedPassword = existing.EncryptedPassword;
                    }
                }
                DatabaseConfigurationStore.Save(configuration);
                Logger.LogInfo(AuditContext, "Database setup saved: " + configuration.ToString());
                if (fromSettings)
                {
                    AuditBLL.Log(
                        AuditContext,
                        "DatabaseSetup",
                        null,
                        null,
                        "\u062a\u063a\u064a\u064a\u0631 \u0625\u0639\u062f\u0627\u062f \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a: " + configuration.ToString());
                }
                return Success("\u062a\u0645 \u062d\u0641\u0638 \u0625\u0639\u062f\u0627\u062f \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u0628\u0646\u062c\u0627\u062d.");
            }
            catch (Exception error)
            {
                return Failure(error);
            }
        }

        private static SetupResult RunOperation(DatabaseSetupModel model, Func<IDatabaseProvider, string> operation)
        {
            try
            {
                IDatabaseProvider provider = RequireValidProvider(model);
                return Success(operation(provider));
            }
            catch (Exception error)
            {
                return Failure(error);
            }
        }

        private static SetupResult Success(string message)
        {
            SetupResult result = new SetupResult();
            result.Success = true;
            result.Message = message;
            return result;
        }

        private static SetupResult Failure(Exception error)
        {
            Logger.LogError(error, "Database setup");
            SetupResult result = new SetupResult();
            result.Success = false;
            result.Message = error.Message;
            return result;
        }

        private static IDatabaseProvider RequireValidProvider(DatabaseSetupModel model)
        {
            return DatabaseProviderFactory.Create(RequireValidConfiguration(model));
        }

        private static DatabaseConfiguration RequireValidConfiguration(DatabaseSetupModel model)
        {
            DatabaseConfiguration configuration;
            List<string> problems = TryToConfiguration(model, out configuration);
            if (problems.Count > 0)
            {
                throw new InvalidOperationException(
                    "\u0625\u0639\u062f\u0627\u062f\u0627\u062a \u063a\u064a\u0631 \u0645\u0643\u062a\u0645\u0644\u0629: " + string.Join(" ", problems.ToArray()));
            }
            return configuration;
        }

        private static List<string> TryToConfiguration(DatabaseSetupModel model, out DatabaseConfiguration configuration)
        {
            configuration = new DatabaseConfiguration();
            if (model == null)
            {
                List<string> missing = new List<string>();
                missing.Add("\u0644\u0627 \u064a\u0648\u062c\u062f \u0646\u0645\u0648\u0630\u062c \u0625\u0639\u062f\u0627\u062f.");
                return missing;
            }
            if (model.EngineCode == (int)DatabaseEngine.Access)
            {
                configuration.Engine = DatabaseEngine.Access;
                configuration.MdbPath = model.MdbPath;
            }
            else if (model.EngineCode == (int)DatabaseEngine.PostgreSqlLocal
                || model.EngineCode == (int)DatabaseEngine.PostgreSqlNetwork)
            {
                configuration.Engine = (DatabaseEngine)model.EngineCode;
                configuration.Host = model.Host;
                configuration.Port = model.Port;
                configuration.DatabaseName = model.DatabaseName;
                configuration.Username = model.Username;
                configuration.SslMode = model.SslMode;
                configuration.TimeoutSeconds = model.TimeoutSeconds;
            }
            else
            {
                List<string> unknown = new List<string>();
                unknown.Add("\u0646\u0648\u0639 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u063a\u064a\u0631 \u0645\u0639\u0631\u0648\u0641.");
                return unknown;
            }
            if (!string.IsNullOrEmpty(model.Password))
            {
                configuration.EncryptedPassword = ProtectedConfig.Protect(model.Password);
            }
            return configuration.Validate();
        }
    }
}
