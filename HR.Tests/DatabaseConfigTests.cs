using System;
using System.Collections.Generic;
using System.IO;
using HR.DAL;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the multi-database abstraction core (dialects,
    /// configuration, DPAPI-protected store, migration planner).
    /// Pure logic only: no real PostgreSQL or Access instance is touched.
    /// </summary>
    internal static class DatabaseConfigTests
    {
        public static void RunAll()
        {
            TestRunner.Run("DB01: Access dialect injects TOP into plain SELECT", TestAccessTopLimit);
            TestRunner.Run("DB02: PostgreSQL dialect appends LIMIT", TestPgLimit);
            TestRunner.Run("DB03: Access dialect handles SELECT DISTINCT with TOP", TestAccessDistinctTop);
            TestRunner.Run("DB04: identity selects differ per engine", TestIdentitySelects);
            TestRunner.Run("DB05: Now functions differ per engine", TestNowFunctions);
            TestRunner.Run("DB06: boolean literals are TRUE/FALSE on both engines", TestBoolLiterals);
            TestRunner.Run("DB07: PG connection string carries the secret; ToString masks it", TestConnectionStringAndMasking);
            TestRunner.Run("DB08: Arabic validation messages per mode", TestArabicValidation);
            TestRunner.Run("DB09: DPAPI roundtrip and corrupt-cipher rejection", TestDpapiRoundtrip);
            TestRunner.Run("DB10: configuration store roundtrip keeps password out of the file", TestStoreRoundtrip);
            TestRunner.Run("DB11: migration planner ordering, duplicates, gaps, newer DB", TestMigrationPlanner);
            TestRunner.Run("DB12: identifier quoting per engine", TestQuoteIdentifier);
            TestRunner.Run("DB13: Access connection string keeps Jet 4.0 provider", TestAccessConnectionString);
            TestRunner.Run("DB14: parameter placeholders differ per engine", TestParameterPlaceholders);
            TestRunner.Run("DB15: provider factory selects the right provider per engine", TestProviderFactorySelection);
            TestRunner.Run("DB16: Access provider basics (connection string, dialect, existence)", TestAccessProviderBasics);
            TestRunner.Run("DB17: PG provider basics and Access-config rejection", TestPgProviderBasics);
            TestRunner.Run("DB18: PG connection without Npgsql gives Arabic guidance", TestPgMissingDriver);
            TestRunner.Run("DB19: connection failure classifier maps errors to Arabic categories", TestFailureClassifier);
            TestRunner.Run("DB20: shared statement splitter strips comments and splits on semicolons", TestStatementSplitter);
        }

        private static void TestAccessTopLimit()
        {
            AccessDialect dialect = new AccessDialect();
            Check.Equal(
                "SELECT TOP 10 * FROM Employees",
                dialect.ApplyLimit("SELECT * FROM Employees", 10),
                "TOP must follow SELECT");
            Check.Equal(
                "SELECT TOP 1   * FROM Employees",
                dialect.ApplyLimit("  SELECT   * FROM Employees  ", 1),
                "leading/trailing whitespace trimmed, SQL body kept verbatim");
        }

        private static void TestPgLimit()
        {
            PostgreSqlDialect dialect = new PostgreSqlDialect();
            Check.Equal(
                "SELECT * FROM Employees LIMIT 25",
                dialect.ApplyLimit("SELECT * FROM Employees", 25),
                "LIMIT appended");
            Check.Equal(
                "SELECT * FROM Employees LIMIT 25",
                dialect.ApplyLimit("SELECT * FROM Employees;", 25),
                "trailing semicolon stripped before LIMIT");
        }

        private static void TestAccessDistinctTop()
        {
            AccessDialect dialect = new AccessDialect();
            Check.Equal(
                "SELECT DISTINCT TOP 5 Name FROM Employees",
                dialect.ApplyLimit("  SELECT DISTINCT Name FROM Employees", 5),
                "TOP placed after DISTINCT");
        }

        private static void TestIdentitySelects()
        {
            Check.Equal("SELECT @@IDENTITY", new AccessDialect().IdentitySelect(), "Jet identity");
            Check.Equal("SELECT LASTVAL()", new PostgreSqlDialect().IdentitySelect(), "PG identity");
        }

        private static void TestNowFunctions()
        {
            Check.Equal("Now()", new AccessDialect().NowFunction, "Jet now");
            Check.Equal("now()", new PostgreSqlDialect().NowFunction, "PG now");
        }

        private static void TestBoolLiterals()
        {
            Check.Equal("TRUE", new AccessDialect().BoolLiteral(true), "Jet true");
            Check.Equal("FALSE", new AccessDialect().BoolLiteral(false), "Jet false");
            Check.Equal("TRUE", new PostgreSqlDialect().BoolLiteral(true), "PG true");
            Check.Equal("FALSE", new PostgreSqlDialect().BoolLiteral(false), "PG false");
        }

        private static void TestConnectionStringAndMasking()
        {
            DatabaseConfiguration configuration = new DatabaseConfiguration();
            configuration.Engine = DatabaseEngine.PostgreSqlNetwork;
            configuration.Host = " 192.168.1.10 ";
            configuration.Port = 5433;
            configuration.DatabaseName = "ModernTime";
            configuration.Username = "moderntime_app";
            configuration.EncryptedPassword = ProtectedConfig.Protect("S3cret!Pass");
            configuration.SslMode = "Require";
            configuration.TimeoutSeconds = 15;

            string connectionString = configuration.BuildConnectionString();
            Check.True(connectionString.Contains("Host=192.168.1.10"), "host trimmed and present");
            Check.True(connectionString.Contains("Port=5433"), "explicit port present");
            Check.True(connectionString.Contains("Password=S3cret!Pass"), "decrypted password only in the live connection string");
            Check.True(connectionString.Contains("SSL Mode=Require"), "explicit SSL mode used");
            Check.True(connectionString.Contains("Timeout=15"), "timeout present");
            Check.True(connectionString.Contains("Pooling=true"), "pooling enabled");

            string masked = configuration.ToString();
            Check.True(masked.Contains("Password=***"), "ToString masks the password");
            Check.True(!masked.Contains("S3cret"), "ToString must never leak the plaintext password");

            DatabaseConfiguration local = new DatabaseConfiguration();
            local.Engine = DatabaseEngine.PostgreSqlLocal;
            local.DatabaseName = "ModernTime";
            local.Username = "app";
            Check.True(local.ToString().Contains("Host=localhost"), "local mode defaults to localhost");
            Check.True(local.GetEffectiveSslMode() == "Disable", "local mode defaults to SSL disabled");
        }

        private static void TestArabicValidation()
        {
            DatabaseConfiguration network = new DatabaseConfiguration();
            network.Engine = DatabaseEngine.PostgreSqlNetwork;
            network.Port = 70000;
            network.SslMode = "Aggressive";
            List<string> problems = network.Validate();
            Check.True(problems.Count >= 4, "network mode with empty host/db/user, bad port and bad SSL is rejected");
            Check.True(problems[0].Contains("\u0645\u0637\u0644\u0648\u0628"), "messages are Arabic");

            DatabaseConfiguration access = new DatabaseConfiguration();
            access.Engine = DatabaseEngine.Access;
            List<string> accessProblems = access.Validate();
            Check.True(accessProblems.Count == 1 && accessProblems[0].Contains("Access"), "Access mode requires an MDB path");

            DatabaseConfiguration valid = new DatabaseConfiguration();
            valid.Engine = DatabaseEngine.PostgreSqlLocal;
            valid.DatabaseName = "ModernTime";
            valid.Username = "moderntime_app";
            valid.EncryptedPassword = ProtectedConfig.Protect("x");
            Check.True(valid.Validate().Count == 0, "valid local PG configuration passes");

            bool threw = false;
            try
            {
                network.BuildConnectionString();
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }
            Check.True(threw, "BuildConnectionString refuses an invalid configuration");
        }

        private static void TestDpapiRoundtrip()
        {
            Check.Equal(string.Empty, ProtectedConfig.Protect(string.Empty), "empty in, empty out");
            Check.Equal(string.Empty, ProtectedConfig.Unprotect(string.Empty), "empty cipher, empty out");

            string cipher = ProtectedConfig.Protect("My$ecret-42");
            Check.True(cipher != "My$ecret-42" && cipher.Length > 0, "cipher differs from plaintext");
            Check.Equal("My$ecret-42", ProtectedConfig.Unprotect(cipher), "roundtrip restores the secret");

            bool threw = false;
            try
            {
                ProtectedConfig.Unprotect("!!! not base64 !!!");
            }
            catch (InvalidOperationException error)
            {
                threw = error.Message.Length > 0;
            }
            Check.True(threw, "corrupt cipher rejected with an Arabic error");
        }

        private static void TestStoreRoundtrip()
        {
            string filePath = Path.Combine(Path.GetTempPath(), "ModernTime_QA_" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                Check.True(DatabaseConfigurationStore.Load(filePath) == null, "missing file loads as null");

                DatabaseConfiguration configuration = new DatabaseConfiguration();
                configuration.Engine = DatabaseEngine.PostgreSqlNetwork;
                configuration.Host = "db.corp.local";
                configuration.Port = 5432;
                configuration.DatabaseName = "ModernTime";
                configuration.Username = "moderntime_app";
                configuration.EncryptedPassword = ProtectedConfig.Protect("Vault#2024");
                configuration.SslMode = "VerifyFull";
                configuration.TimeoutSeconds = 30;
                DatabaseConfigurationStore.Save(configuration, filePath);

                Check.True(File.Exists(filePath), "file written");
                string onDisk = File.ReadAllText(filePath);
                Check.True(!onDisk.Contains("Vault#2024"), "plaintext password must never reach the file");
                Check.True(onDisk.Contains("db.corp.local"), "non-secret settings are on disk");

                DatabaseConfiguration loaded = DatabaseConfigurationStore.Load(filePath);
                Check.True(loaded != null, "roundtrip returns a configuration");
                Check.True(loaded.Engine == DatabaseEngine.PostgreSqlNetwork, "engine roundtrips");
                Check.Equal("Vault#2024", ProtectedConfig.Unprotect(loaded.EncryptedPassword), "DPAPI cipher roundtrips through the file");
            }
            finally
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
        }

        private static void TestMigrationPlanner()
        {
            SchemaMigration m1 = new SchemaMigration(1, "baseline", new string[] { "SELECT 1;" });
            SchemaMigration m2 = new SchemaMigration(2, "add column", new string[] { "SELECT 2;" });
            SchemaMigration m3 = new SchemaMigration(3, "add index", new string[] { "SELECT 3;" });

            MigrationPlan fresh = SchemaMigrationPlanner.Plan(
                new List<SchemaMigration>(new SchemaMigration[] { m3, m1, m2 }), new int[0]);
            Check.True(fresh.IsValid, "fresh database has no errors");
            Check.True(fresh.Pending.Count == 3, "all migrations pending on a fresh database");
            Check.True(fresh.Pending[0].Version == 1 && fresh.Pending[2].Version == 3, "pending ordered ascending regardless of input order");

            MigrationPlan partial = SchemaMigrationPlanner.Plan(
                new List<SchemaMigration>(new SchemaMigration[] { m1, m2, m3 }), new int[] { 1 });
            Check.True(partial.IsValid && partial.Pending.Count == 2 && partial.Pending[0].Version == 2, "only unapplied versions are pending");

            MigrationPlan duplicates = SchemaMigrationPlanner.Plan(
                new List<SchemaMigration>(new SchemaMigration[] { m1, m2, m2 }), new int[] { 1 });
            Check.True(!duplicates.IsValid && duplicates.Errors[0].Contains("2"), "duplicate version rejected");

            MigrationPlan gap = SchemaMigrationPlanner.Plan(
                new List<SchemaMigration>(new SchemaMigration[] { m1, m2, m3 }), new int[] { 1, 3 });
            Check.True(!gap.IsValid && gap.Errors.Count >= 1, "skipped version between applied versions rejected");

            MigrationPlan ahead = SchemaMigrationPlanner.Plan(
                new List<SchemaMigration>(new SchemaMigration[] { m1, m2, m3 }), new int[] { 1, 2, 9 });
            Check.True(!ahead.IsValid, "database newer than the application rejected");
            Check.True(ahead.Pending.Count == 1 && ahead.Pending[0].Version == 3, "v3 still pending even when invalid");
        }

        private static void TestQuoteIdentifier()
        {
            Check.Equal("[Employees]", new AccessDialect().QuoteIdentifier("Employees"), "Jet bracket quoting");
            Check.Equal("\"Attendance\"", new PostgreSqlDialect().QuoteIdentifier("Attendance"), "PG double-quote quoting");
            Check.Equal("\"we\"\"ird\"", new PostgreSqlDialect().QuoteIdentifier("we\"ird"), "PG embedded quote doubled");

            bool threw = false;
            try
            {
                new AccessDialect().QuoteIdentifier("bad]name");
            }
            catch (ArgumentException)
            {
                threw = true;
            }
            Check.True(threw, "Jet identifier containing ']' is rejected");
        }

        private static void TestParameterPlaceholders()
        {
            Check.Equal("?", new AccessDialect().ParameterPlaceholder(0), "Jet placeholder is positional '?'");
            Check.Equal("?", new AccessDialect().ParameterPlaceholder(7), "Jet placeholder ignores the index");
            Check.Equal("@p0", new PostgreSqlDialect().ParameterPlaceholder(0), "PG named marker p0");
            Check.Equal("@p12", new PostgreSqlDialect().ParameterPlaceholder(12), "PG named marker p12");
        }

        private static void TestProviderFactorySelection()
        {
            DatabaseConfiguration access = new DatabaseConfiguration();
            access.Engine = DatabaseEngine.Access;
            access.MdbPath = "C:\\Data\\ModernTime.mdb";
            IDatabaseProvider accessProvider = DatabaseProviderFactory.Create(access);
            Check.True(accessProvider is AccessDatabaseProvider, "Access engine yields AccessDatabaseProvider");

            DatabaseConfiguration network = new DatabaseConfiguration();
            network.Engine = DatabaseEngine.PostgreSqlNetwork;
            network.Host = "db.corp.local";
            network.DatabaseName = "ModernTime";
            network.Username = "moderntime_app";
            network.EncryptedPassword = ProtectedConfig.Protect("x");
            IDatabaseProvider pgProvider = DatabaseProviderFactory.Create(network);
            Check.True(pgProvider is PostgreSqlDatabaseProvider, "PG engine yields PostgreSqlDatabaseProvider");

            bool threw = false;
            try
            {
                DatabaseProviderFactory.Create(new DatabaseConfiguration { Engine = (DatabaseEngine)99 });
            }
            catch (InvalidOperationException error)
            {
                threw = error.Message.Contains("\u063a\u064a\u0631 \u0645\u0639\u0631\u0648\u0641");
            }
            Check.True(threw, "unknown engine rejected in Arabic");
        }

        private static void TestAccessProviderBasics()
        {
            AccessDatabaseProvider provider = new AccessDatabaseProvider("Z:\\Definitely\\Missing\\ModernTime.mdb");
            Check.True(provider.Engine == DatabaseEngine.Access, "engine is Access");
            Check.True(provider.Dialect is AccessDialect, "dialect is AccessDialect");
            Check.True(provider.ConnectionString.Contains("Microsoft.Jet.OLEDB.4.0"), "Jet provider in connection string");
            Check.True(!provider.DatabaseExists(), "missing MDB reported as not existing");
            Check.True(!provider.IsInitialized(), "missing MDB reported as not initialized");
        }

        private static void TestPgProviderBasics()
        {
            DatabaseConfiguration configuration = new DatabaseConfiguration();
            configuration.Engine = DatabaseEngine.PostgreSqlLocal;
            configuration.DatabaseName = "ModernTime";
            configuration.Username = "moderntime_app";
            configuration.EncryptedPassword = ProtectedConfig.Protect("x");
            PostgreSqlDatabaseProvider provider = new PostgreSqlDatabaseProvider(configuration);
            Check.True(provider.Engine == DatabaseEngine.PostgreSqlLocal, "engine is PG local");
            Check.True(provider.Dialect is PostgreSqlDialect, "dialect is PostgreSqlDialect");
            Check.True(provider.ConnectionString.Contains("Database=ModernTime"), "database name in connection string");

            bool threw = false;
            try
            {
                new PostgreSqlDatabaseProvider(new DatabaseConfiguration());
            }
            catch (ArgumentException)
            {
                threw = true;
            }
            Check.True(threw, "Access configuration rejected by the PG provider");
        }

        private static void TestPgMissingDriver()
        {
            DatabaseConfiguration configuration = new DatabaseConfiguration();
            configuration.Engine = DatabaseEngine.PostgreSqlLocal;
            configuration.DatabaseName = "ModernTime";
            configuration.Username = "moderntime_app";
            configuration.EncryptedPassword = ProtectedConfig.Protect("x");
            PostgreSqlDatabaseProvider provider = new PostgreSqlDatabaseProvider(configuration);
            bool threw = false;
            try
            {
                provider.CreateOpenConnection();
            }
            catch (InvalidOperationException error)
            {
                threw = error.Message.Contains("Npgsql");
            }
            Check.True(threw, "without Npgsql the provider explains the missing driver in Arabic");
        }

        private static void TestFailureClassifier()
        {
            Check.True(ConnectionFailureClassifier.Classify(new Exception("FATAL: password authentication failed for user \"app\" (28P01)"))
                == DatabaseFailureCategory.AuthenticationFailed, "28P01 -> authentication");
            Check.True(ConnectionFailureClassifier.Classify(new Exception("database \"ModernTime\" does not exist"))
                == DatabaseFailureCategory.DatabaseMissing, "missing database -> DatabaseMissing");
            Check.True(ConnectionFailureClassifier.Classify(new Exception("NpgsqlException: Connection refused"))
                == DatabaseFailureCategory.ServerNotInstalledOrStopped, "connection refused -> server stopped/not installed");
            Check.True(ConnectionFailureClassifier.Classify(new System.Net.Sockets.SocketException())
                == DatabaseFailureCategory.Unreachable, "socket failure -> unreachable");
            Check.True(ConnectionFailureClassifier.Classify(new Exception("Authentication method 10 not supported"))
                == DatabaseFailureCategory.IncompatibleVersion, "SCRAM negotiation failure -> incompatible version");
            Check.True(ConnectionFailureClassifier.Classify(new Exception("anything else",
                new Exception("28P01 secret")))
                == DatabaseFailureCategory.AuthenticationFailed, "inner exceptions are walked");
            Check.True(ConnectionFailureClassifier.ArabicMessage(DatabaseFailureCategory.AuthenticationFailed).Length > 0
                && ConnectionFailureClassifier.ArabicMessage(DatabaseFailureCategory.ServerNotInstalledOrStopped).Length > 0,
                "Arabic messages exist for the main categories");
        }

        private static void TestStatementSplitter()
        {
            List<string> statements = DbInitializer.SplitStatements(
                "-- header comment\nCREATE TABLE A (Id LONG);\n-- between\nINSERT INTO A VALUES (1);\n");
            Check.True(statements.Count == 2, "comment lines dropped, two statements kept");
            Check.Equal("CREATE TABLE A (Id LONG)", statements[0], "whitespace trimmed");
            Check.True(DbInitializer.SplitStatements(null) != null && DbInitializer.SplitStatements(null).Count == 0,
                "null script yields an empty list");
        }

        private static void TestAccessConnectionString()
        {
            string connectionString = Db.BuildConnectionString("C:\\Data\\ModernTime.mdb");
            Check.True(connectionString.Contains("Microsoft.Jet.OLEDB.4.0"), "Jet 4.0 provider kept");
            Check.True(connectionString.Contains("ModernTime.mdb"), "database path present");
            Check.True(connectionString.Contains("Persist Security Info=False"), "no credential persistence");
        }
    }
}
