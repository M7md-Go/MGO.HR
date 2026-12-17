using System;
using System.Data.Common;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using HR.Helpers;

namespace HR.DAL
{
    /// <summary>
    /// Microsoft Access (Jet 4.0) provider. Preserves the current behavior of
    /// the static Db facade verbatim; the facade itself stays the Access
    /// implementation detail used by the existing DAL classes.
    /// </summary>
    public class AccessDatabaseProvider : IDatabaseProvider
    {
        private static readonly string[] CoreTables = new string[]
        {
            "Employees", "Attendance", "Shifts", "AppSettings"
        };

        private readonly string _mdbPath;

        public AccessDatabaseProvider(string mdbPath)
        {
            if (string.IsNullOrWhiteSpace(mdbPath))
            {
                throw new ArgumentException("\u0645\u0633\u0627\u0631 \u0645\u0644\u0641 \u0642\u0627\u0639\u062f\u0629 Access \u0645\u0637\u0644\u0648\u0628.");
            }
            _mdbPath = mdbPath;
            Dialect = new AccessDialect();
        }

        public DatabaseEngine Engine
        {
            get { return DatabaseEngine.Access; }
        }

        public IDatabaseDialect Dialect { get; private set; }

        public string ConnectionString
        {
            get { return Db.BuildConnectionString(_mdbPath); }
        }

        public DbConnection CreateOpenConnection()
        {
            OleDbConnection connection = new OleDbConnection(ConnectionString);
            try
            {
                connection.Open();
            }
            catch (OleDbException error)
            {
                throw ConnectionFailureClassifier.Explain(error, null);
            }
            return connection;
        }

        public bool DatabaseExists()
        {
            return File.Exists(_mdbPath);
        }

        public void CreateDatabase()
        {
            DbInitializer.CreateDatabaseFile(_mdbPath);
        }

        public bool IsInitialized()
        {
            if (!DatabaseExists())
            {
                return false;
            }
            using (OleDbConnection connection = new OleDbConnection(ConnectionString))
            {
                connection.Open();
                HashSet<string> tables = ReadTableNames(connection);
                foreach (string table in CoreTables)
                {
                    if (!tables.Contains(table))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public void Initialize()
        {
            if (IsInitialized())
            {
                // Schema already present (a shipped .mdb or a previous run):
                // the Jet DDL script has no IF NOT EXISTS, and re-running it
                // on a populated database aborts on the first existing object
                // with "Table 'Companies' already exists". Column upgrades and
                // setting/permission seeds still run afterwards via
                // DbInitializer.EnsureInitialized/ApplySchemaUpgrades.
                return;
            }
            DbInitializer.ExecuteSchemaScript(_mdbPath);
        }

        public bool TableExists(string tableName)
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                throw new ArgumentException("\u0627\u0633\u0645 \u0627\u0644\u062c\u062f\u0648\u0644 \u0645\u0637\u0644\u0648\u0628.");
            }
            using (OleDbConnection connection = new OleDbConnection(ConnectionString))
            {
                connection.Open();
                return ReadTableNames(connection).Contains(tableName);
            }
        }

        public void ExecuteInTransaction(IList<string> statements)
        {
            if (statements == null || statements.Count == 0)
            {
                throw new ArgumentException("\u0642\u0627\u0626\u0645\u0629 \u0627\u0644\u0623\u0648\u0627\u0645\u0631 \u0645\u0637\u0644\u0648\u0628\u0629.");
            }
            using (OleDbConnection connection = new OleDbConnection(ConnectionString))
            {
                connection.Open();
                using (OleDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        foreach (string statement in statements)
                        {
                            using (OleDbCommand command = new OleDbCommand(statement, connection, transaction))
                            {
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
                            Logger.LogError(rollbackError, "Access transaction rollback");
                        }
                        throw;
                    }
                }
            }
        }

        public void EnsureSchemaVersionTable()
        {
            if (!TableExists("SchemaVersion"))
            {
                ExecuteInTransaction(new string[]
                {
                    "CREATE TABLE SchemaVersion (VersionNum LONG NOT NULL CONSTRAINT PK_SchemaVersion PRIMARY KEY, " +
                    "AppliedAt DATETIME NOT NULL, AppliedBy LONGCHAR, Description LONGCHAR)"
                });
            }
        }

        private static HashSet<string> ReadTableNames(OleDbConnection connection)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DataTable tables = connection.GetOleDbSchemaTable(
                OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
            if (tables != null)
            {
                foreach (DataRow row in tables.Rows)
                {
                    object nameValue = row["TABLE_NAME"];
                    if (nameValue != null)
                    {
                        names.Add(Convert.ToString(nameValue));
                    }
                }
            }
            return names;
        }
    }
}
