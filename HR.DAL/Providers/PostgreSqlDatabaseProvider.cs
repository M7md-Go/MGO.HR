using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Common;
using System.IO;
using System.Reflection;
using System.Text;
using HR.Helpers;

namespace HR.DAL
{
    /// <summary>
    /// PostgreSQL provider (Local and Network modes). Npgsql is resolved at
    /// runtime — first via DbProviderFactories (optional App.config entry),
    /// then via reflection on Npgsql.dll placed beside the executable — so
    /// this assembly has no compile-time Npgsql dependency and the deployed
    /// Npgsql 4.1+ version is free to move. All SQL here is PostgreSQL-only;
    /// no Jet/Access constructs appear in this class.
    /// </summary>
    public class PostgreSqlDatabaseProvider : IDatabaseProvider
    {
        private static readonly string[] CoreTables = new string[]
        {
            "Employees", "Attendance", "Shifts", "AppSettings"
        };

        private const string AdminDatabase = "postgres";

        private readonly DatabaseConfiguration _config;

        public PostgreSqlDatabaseProvider(DatabaseConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException("configuration");
            }
            if (!configuration.IsPostgreSql)
            {
                throw new ArgumentException("\u0627\u0644\u0625\u0639\u062f\u0627\u062f \u0627\u0644\u0645\u0639\u0637\u0649 \u0644\u064a\u0633 \u0644\u0648\u0636\u0639 PostgreSQL.");
            }
            _config = configuration;
            Dialect = new PostgreSqlDialect();
        }

        public DatabaseEngine Engine
        {
            get { return _config.Engine; }
        }

        public IDatabaseDialect Dialect { get; private set; }

        public string ConnectionString
        {
            get { return _config.BuildConnectionString(); }
        }

        public DbConnection CreateOpenConnection()
        {
            DbConnection connection;
            try
            {
                connection = GetFactory().CreateConnection();
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            if (connection == null)
            {
                throw new InvalidOperationException(
                    "\u0645\u0643\u062a\u0628\u0629 Npgsql \u0644\u0627 \u062a\u0648\u0641\u0631 \u0645\u0632\u0648\u0651\u062f \u0627\u062a\u0635\u0627\u0644 \u0635\u0627\u0644\u062d.");
            }
            connection.ConnectionString = ConnectionString;
            try
            {
                connection.Open();
            }
            catch (Exception error)
            {
                throw ConnectionFailureClassifier.Explain(error, _config);
            }
            return connection;
        }

        public bool DatabaseExists()
        {
            using (DbConnection connection = OpenAdminConnection())
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT COUNT(*) FROM pg_database WHERE datname = @datname";
                DbParameter parameter = command.CreateParameter();
                parameter.ParameterName = "@datname";
                parameter.Value = _config.DatabaseName.Trim();
                command.Parameters.Add(parameter);
                return Convert.ToInt64(command.ExecuteScalar()) > 0;
            }
        }

        public void CreateDatabase()
        {
            using (DbConnection connection = OpenAdminConnection())
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "CREATE DATABASE " + Dialect.QuoteIdentifier(_config.DatabaseName.Trim()) + " ENCODING 'UTF8'";
                command.ExecuteNonQuery();
            }
        }

        public bool IsInitialized()
        {
            using (DbConnection connection = CreateOpenConnection())
            {
                foreach (string table in CoreTables)
                {
                    if (!TableExistsOn(connection, table))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public void Initialize()
        {
            string schemaPath = ResolveSchemaPath();
            if (!File.Exists(schemaPath))
            {
                throw new FileNotFoundException("\u0645\u0644\u0641 \u0645\u062e\u0637\u0637 PostgreSQL \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f: " + schemaPath);
            }
            List<string> statements = DbInitializer.SplitStatements(File.ReadAllText(schemaPath, Encoding.UTF8));
            ExecuteInTransaction(statements);
        }

        public bool TableExists(string tableName)
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                throw new ArgumentException("\u0627\u0633\u0645 \u0627\u0644\u062c\u062f\u0648\u0644 \u0645\u0637\u0644\u0648\u0628.");
            }
            using (DbConnection connection = CreateOpenConnection())
            {
                return TableExistsOn(connection, tableName);
            }
        }

        public void ExecuteInTransaction(IList<string> statements)
        {
            if (statements == null || statements.Count == 0)
            {
                throw new ArgumentException("\u0642\u0627\u0626\u0645\u0629 \u0627\u0644\u0623\u0648\u0627\u0645\u0631 \u0645\u0637\u0644\u0648\u0628\u0629.");
            }
            using (DbConnection connection = CreateOpenConnection())
            using (DbTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    foreach (string statement in statements)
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
                    catch (Exception rollbackError)
                    {
                        Logger.LogError(rollbackError, "PostgreSQL transaction rollback");
                    }
                    throw;
                }
            }
        }

        public void EnsureSchemaVersionTable()
        {
            ExecuteInTransaction(new string[]
            {
                "CREATE TABLE IF NOT EXISTS SchemaVersion (VersionNum INTEGER NOT NULL PRIMARY KEY, " +
                "AppliedAt TIMESTAMP(0) NOT NULL DEFAULT now(), AppliedBy TEXT, Description TEXT)"
            });
        }

        private DbConnection OpenAdminConnection()
        {
            DatabaseConfiguration admin = new DatabaseConfiguration();
            admin.Engine = _config.Engine;
            admin.Host = _config.Host;
            admin.Port = _config.Port;
            admin.DatabaseName = AdminDatabase;
            admin.Username = _config.Username;
            admin.EncryptedPassword = _config.EncryptedPassword;
            admin.SslMode = _config.SslMode;
            admin.TimeoutSeconds = _config.TimeoutSeconds;
            DbConnection connection = GetFactory().CreateConnection();
            connection.ConnectionString = admin.BuildConnectionString();
            try
            {
                connection.Open();
            }
            catch (Exception error)
            {
                throw ConnectionFailureClassifier.Explain(error, _config);
            }
            return connection;
        }

        private static bool TableExistsOn(DbConnection connection, string tableName)
        {
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT COUNT(*) FROM information_schema.tables " +
                    "WHERE table_schema = current_schema() AND lower(table_name) = lower(@tableName)";
                DbParameter parameter = command.CreateParameter();
                parameter.ParameterName = "@tableName";
                parameter.Value = tableName;
                command.Parameters.Add(parameter);
                return Convert.ToInt64(command.ExecuteScalar()) > 0;
            }
        }

        private static string ResolveSchemaPath()
        {
            string configured = ConfigurationManager.AppSettings["PostgreSqlSchemaPath"];
            if (string.IsNullOrWhiteSpace(configured))
            {
                string dataCandidate = Path.Combine(HR.Helpers.AppContext.DataFolder, "Database", "PostgreSQL_Schema.sql");
                if (File.Exists(dataCandidate))
                {
                    return dataCandidate;
                }
                string programCandidate = Path.Combine(HR.Helpers.AppContext.ProgramFolder, "Database", "PostgreSQL_Schema.sql");
                if (File.Exists(programCandidate))
                {
                    return programCandidate;
                }
                return dataCandidate;
            }
            if (Path.IsPathRooted(configured))
            {
                return configured;
            }
            return Path.Combine(HR.Helpers.AppContext.ContentFolder, configured);
        }

        private static DbProviderFactory GetFactory()
        {
            try
            {
                DbProviderFactory registered = DbProviderFactories.GetFactory("Npgsql");
                if (registered != null)
                {
                    return registered;
                }
            }
            catch (ArgumentException)
            {
            }
            catch (ConfigurationErrorsException)
            {
            }
            try
            {
                Assembly npgsql = Assembly.Load("Npgsql");
                Type factoryType = npgsql.GetType("Npgsql.NpgsqlFactory");
                if (factoryType == null)
                {
                    throw new InvalidOperationException(NpgsqlMissingMessage());
                }
                object instance = null;
                FieldInfo field = factoryType.GetField("Instance");
                if (field != null)
                {
                    instance = field.GetValue(null);
                }
                if (instance == null)
                {
                    PropertyInfo property = factoryType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                    if (property != null)
                    {
                        instance = property.GetValue(null, null);
                    }
                }
                DbProviderFactory factory = instance as DbProviderFactory;
                if (factory == null)
                {
                    throw new InvalidOperationException(NpgsqlMissingMessage());
                }
                return factory;
            }
            catch (FileNotFoundException error)
            {
                throw new InvalidOperationException(NpgsqlMissingMessage(), error);
            }
        }

        private static string NpgsqlMissingMessage()
        {
            return "\u0645\u0643\u062a\u0628\u0629 Npgsql.dll \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f\u0629 \u0628\u062c\u0627\u0646\u0628 \u0627\u0644\u0628\u0631\u0646\u0627\u0645\u062c. "
                + "\u0627\u0644\u0648\u0636\u0639\u0627\u0646 PostgreSQL (\u0645\u062d\u0644\u064a/\u0634\u0628\u0643\u0629) \u064a\u062a\u0637\u0644\u0628\u0627\u0646 \u0647\u0630\u0647 \u0627\u0644\u0645\u0643\u062a\u0628\u0629 \u0627\u0644\u062a\u064a \u062a\u062d\u0645\u0644\u0647\u0627 \u062d\u0632\u0645\u0629 \u0627\u0644\u062a\u062b\u0628\u064a\u062a.";
        }
    }
}
