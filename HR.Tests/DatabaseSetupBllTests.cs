using System;
using System.Collections.Generic;
using System.IO;
using HR.BLL;
using HR.DAL;
using HR.Entities;
using HR.Helpers;
using AppContext = HR.Helpers.AppContext;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the database setup workflow (BLL mapping, first-run save,
    /// password-unchanged semantics, permission gating of the settings flow).
    /// Pure logic only: no real PostgreSQL server or OleDb provider is touched.
    /// </summary>
    internal static class DatabaseSetupBllTests
    {
        public static void RunAll()
        {
            TestRunner.Run("DB21: setup model validation maps to Arabic problems", TestValidationMapping);
            TestRunner.Run("DB22: first-run save + load roundtrip keeps the password off disk and out of the model", TestSaveLoadRoundtrip);
            TestRunner.Run("DB23: blank password reuses the stored DPAPI cipher (unchanged semantics)", TestPasswordUnchangedReuse);
            TestRunner.Run("DB24: settings flow is permission gated; first-run flow is not", TestPermissionGating);
            TestRunner.Run("DB25: invalid setup models fail operations with Arabic guidance", TestInvalidModelFailures);
            TestRunner.Run("DB26: VerifyInstallation reports missing databases and invalid models in Arabic", TestVerifyInstallation);
        }

        private static void TestValidationMapping()
        {
            DatabaseSetupModel noPath = new DatabaseSetupModel();
            noPath.EngineCode = 0;
            List<string> problems = DatabaseSetupBLL.Validate(noPath);
            Check.True(problems.Count > 0 && problems[0].Contains("\u0645\u0637\u0644\u0648\u0628"),
                "Access without a path reports a required-field problem");

            DatabaseSetupModel unknownEngine = new DatabaseSetupModel();
            unknownEngine.EngineCode = 7;
            List<string> unknown = DatabaseSetupBLL.Validate(unknownEngine);
            Check.True(unknown.Count > 0 && unknown[0].Contains("\u063a\u064a\u0631 \u0645\u0639\u0631\u0648\u0641"),
                "unknown engine code reports an unknown-type problem");

            DatabaseSetupModel noHost = new DatabaseSetupModel();
            noHost.EngineCode = 2;
            noHost.DatabaseName = "hr";
            noHost.Username = "app";
            List<string> network = DatabaseSetupBLL.Validate(noHost);
            Check.True(network.Count > 0 && network[0].Contains("Host"),
                "network PG without a host reports the host requirement");
        }

        private static void TestSaveLoadRoundtrip()
        {
            try
            {
                DatabaseSetupModel model = new DatabaseSetupModel();
                model.EngineCode = 0;
                model.MdbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".mdb");
                model.Password = "S3cret#2024";
                DatabaseSetupBLL.SetupResult save = DatabaseSetupBLL.SaveConfiguration(model);
                Check.True(save.Success, "first-run save succeeds: " + save.Message);

                string savedXml = File.ReadAllText(DatabaseConfigurationStore.DefaultFilePath);
                Check.True(!savedXml.Contains("S3cret#2024"),
                    "plaintext password never reaches the configuration file");

                DatabaseSetupModel loaded = DatabaseSetupBLL.LoadSavedConfiguration();
                Check.True(loaded != null, "saved configuration loads");
                Check.Equal(0, loaded.EngineCode, "engine code roundtrips");
                Check.Equal(model.MdbPath, loaded.MdbPath, "mdb path roundtrips");
                Check.Equal(string.Empty, loaded.Password, "the password is never exposed back to the UI");

                Check.True(DatabaseSetupBLL.HasSavedConfiguration(), "HasSavedConfiguration sees the file");
            }
            finally
            {
                if (File.Exists(DatabaseConfigurationStore.DefaultFilePath))
                {
                    File.Delete(DatabaseConfigurationStore.DefaultFilePath);
                }
            }
        }

        private static void TestPasswordUnchangedReuse()
        {
            try
            {
                DatabaseSetupModel model = new DatabaseSetupModel();
                model.EngineCode = 2;
                model.Host = "db.internal";
                model.DatabaseName = "moderntime";
                model.Username = "hrapp";
                model.Password = "Vault#2024";
                model.SslMode = "Require";
                DatabaseSetupBLL.SetupResult first = DatabaseSetupBLL.SaveConfiguration(model);
                Check.True(first.Success, "initial PG save succeeds: " + first.Message);

                DatabaseSetupModel edit = DatabaseSetupBLL.LoadSavedConfiguration();
                edit.TimeoutSeconds = 20;
                DatabaseSetupBLL.SetupResult second = DatabaseSetupBLL.SaveConfiguration(edit);
                Check.True(second.Success, "blank-password save succeeds: " + second.Message);

                DatabaseConfiguration saved = DatabaseConfigurationStore.Load();
                Check.Equal(20, saved.TimeoutSeconds, "non-secret edit persisted");
                Check.True(!string.IsNullOrEmpty(saved.EncryptedPassword),
                    "blank-password save kept the stored DPAPI cipher");
                string connectionString = saved.BuildConnectionString();
                Check.True(connectionString.Contains("Vault#2024"),
                    "the reused cipher decrypts to the original password");
            }
            finally
            {
                if (File.Exists(DatabaseConfigurationStore.DefaultFilePath))
                {
                    File.Delete(DatabaseConfigurationStore.DefaultFilePath);
                }
            }
        }

        private static void TestPermissionGating()
        {
            try
            {
                AppContext.ClearSession();
                DatabaseSetupModel model = new DatabaseSetupModel();
                model.EngineCode = 0;
                model.MdbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".mdb");

                bool gated = false;
                try
                {
                    DatabaseSetupBLL.SaveConfigurationForSettings(model);
                }
                catch (System.Security.SecurityException)
                {
                    gated = true;
                }
                Check.True(gated, "settings save without a session is rejected");

                HR.Entities.User admin = new HR.Entities.User();
                admin.UserId = 1;
                admin.Username = "admin";
                AppContext.SetSession(admin, true, new string[] { "Database.Manage" });
                DatabaseSetupBLL.SetupResult save = DatabaseSetupBLL.SaveConfigurationForSettings(model);
                Check.True(save.Success, "settings save with the manage permission succeeds: " + save.Message);

                DatabaseSetupBLL.SetupResult firstRun = DatabaseSetupBLL.SaveConfiguration(model);
                Check.True(firstRun.Success, "first-run save works regardless of session");
            }
            finally
            {
                AppContext.ClearSession();
                if (File.Exists(DatabaseConfigurationStore.DefaultFilePath))
                {
                    File.Delete(DatabaseConfigurationStore.DefaultFilePath);
                }
            }
        }

        private static void TestInvalidModelFailures()
        {
            DatabaseSetupModel unknownEngine = new DatabaseSetupModel();
            unknownEngine.EngineCode = 9;
            DatabaseSetupBLL.SetupResult test = DatabaseSetupBLL.TestConnection(unknownEngine);
            Check.True(!test.Success, "test connection on an unknown engine fails");
            Check.True(test.Message.Contains("\u063a\u064a\u0631 \u0645\u0639\u0631\u0648\u0641"),
                "the failure message names the unknown engine in Arabic");

            DatabaseSetupBLL.SetupResult bootstrap = DatabaseSetupBLL.BootstrapPostgreSql(unknownEngine);
            Check.True(!bootstrap.Success, "bootstrap on an unknown engine fails");

            DatabaseSetupModel noHost = new DatabaseSetupModel();
            noHost.EngineCode = 2;
            DatabaseSetupBLL.SetupResult create = DatabaseSetupBLL.CreateDatabase(noHost);
            Check.True(!create.Success && create.Message.Contains("\u063a\u064a\u0631 \u0645\u0643\u062a\u0645\u0644\u0629"),
                "create on an incomplete model fails with the incomplete-settings message");

            List<string> nullValidation = DatabaseSetupBLL.Validate(null);
            Check.True(nullValidation.Count == 1, "null model yields exactly one problem");
        }

        private static void TestVerifyInstallation()
        {
            DatabaseSetupModel unknownEngine = new DatabaseSetupModel();
            unknownEngine.EngineCode = 9;
            DatabaseSetupBLL.SetupResult invalid = DatabaseSetupBLL.VerifyInstallation(unknownEngine);
            Check.True(!invalid.Success && invalid.Message.Contains("\u063a\u064a\u0631 \u0645\u0639\u0631\u0648\u0641"),
                "verification on an unknown engine fails with the unknown-type message");

            DatabaseSetupModel missingFile = new DatabaseSetupModel();
            missingFile.EngineCode = 0;
            missingFile.MdbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".mdb");
            DatabaseSetupBLL.SetupResult missing = DatabaseSetupBLL.VerifyInstallation(missingFile);
            Check.True(!missing.Success && missing.Message.Contains("\u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f\u0629"),
                "verification on a nonexistent Access file reports the missing-database message");
        }
    }
}
