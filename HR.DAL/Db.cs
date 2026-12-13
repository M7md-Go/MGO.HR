using System;
using System.Data.Common;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.DAL
{
    /// <summary>
    /// Central database access helper for Microsoft Access (Jet 4.0).
    /// All SQL in the application is parameterized through this class (rule: no SQL in Forms).
    /// </summary>
    public static class Db
    {
        private static string _connectionString;
        private static bool _postgreSqlActive;
        private static IDatabaseProvider _postgreSqlProvider;

        /// <summary>
        /// Activates the database engine for the static facade from a saved
        /// configuration (null or Access keeps the legacy Jet path untouched).
        /// Called once at composition root after the first-run setup gate; on
        /// PostgreSQL every statement passes through PostgreSqlSqlTranslator
        /// and parameters are re-hosted on engine-native parameters.
        /// </summary>
        public static void Activate(DatabaseConfiguration configuration)
        {
            if (configuration == null || configuration.Engine == DatabaseEngine.Access)
            {
                _postgreSqlActive = false;
                _postgreSqlProvider = null;
                return;
            }
            _postgreSqlProvider = DatabaseProviderFactory.Create(configuration);
            _postgreSqlActive = true;
        }

        /// <summary>True when the static facade is routed to PostgreSQL.</summary>
        public static bool IsPostgreSqlActive
        {
            get { return _postgreSqlActive; }
        }

        /// <summary>Jet 4.0 connection string built from AppContext.DatabasePath.</summary>
        public static string ConnectionString
        {
            get
            {
                if (_connectionString == null)
                {
                    _connectionString = BuildConnectionString(AppContext.DatabasePath);
                }
                return _connectionString;
            }
        }

        /// <summary>Re-reads the connection string (used after Backup/Restore changes the path).</summary>
        public static void ResetConnectionString()
        {
            _connectionString = null;
        }

        /// <summary>Builds a Jet connection string with record-level locking.</summary>
        public static string BuildConnectionString(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
            {
                throw new InvalidOperationException("مسار قاعدة البيانات غير محدد.");
            }
            OleDbConnectionStringBuilder builder = new OleDbConnectionStringBuilder();
            builder.Provider = "Microsoft.Jet.OLEDB.4.0";
            builder.DataSource = databasePath;
            builder["Jet OLEDB:Database Locking Mode"] = 1;
            builder["Persist Security Info"] = false;
            return builder.ConnectionString;
        }

        /// <summary>Creates a new open connection on the active engine (caller disposes).</summary>
        public static DbConnection CreateConnection()
        {
            if (_postgreSqlActive)
            {
                return _postgreSqlProvider.CreateOpenConnection();
            }
            OleDbConnection connection = new OleDbConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        /// <summary>
        /// Sets command text with engine translation applied — the single
        /// entry point for statements assigned after command creation
        /// (re-pointed commands, loop branches, identity selects).
        /// </summary>
        public static void SetCommandText(DbCommand command, string sql)
        {
            command.CommandText = _postgreSqlActive
                ? PostgreSqlSqlTranslator.ToPostgreSql(sql)
                : sql;
        }

        /// <summary>
        /// Creates a provider command on an open connection (the ADO.NET base
        /// type all repositories use instead of constructing OleDbCommand).
        /// </summary>
        public static DbCommand CreateCommand(string sql, DbConnection connection)
        {
            DbCommand command = connection.CreateCommand();
            command.CommandText = _postgreSqlActive
                ? PostgreSqlSqlTranslator.ToPostgreSql(sql)
                : sql;
            return command;
        }

        /// <summary>
        /// Creates a provider command bound to an open transaction from the
        /// same connection (both engines reject foreign transactions).
        /// </summary>
        public static DbCommand CreateCommand(string sql, DbConnection connection, DbTransaction transaction)
        {
            if (transaction == null || !ReferenceEquals(transaction.Connection, connection))
            {
                throw new InvalidOperationException(
                    "\u064a\u062c\u0628 \u0623\u0646 \u062a\u0643\u0648\u0646 \u0627\u0644\u0645\u0639\u0627\u0645\u0644\u0629 \u0645\u0646\u0634\u0623\u0629 \u0645\u0646 \u0646\u0641\u0633 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0627\u0644\u0645\u0639\u0637\u0649.");
            }
            DbCommand command = CreateCommand(sql, connection);
            command.Transaction = transaction;
            return command;
        }

        /// <summary>
        /// Opens an arbitrary Jet MDB file and reads its catalog — used to
        /// verify backup copies are genuine, openable Access databases. The
        /// OleDb catalog introspection is confined to this Access facade.
        /// </summary>
        public static void VerifyJetFileOpens(string databasePath)
        {
            using (OleDbConnection connection = new OleDbConnection(BuildConnectionString(databasePath)))
            {
                connection.Open();
                connection.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
            }
        }

        /// <summary>Creates an OleDbType parameter; null values are converted to DBNull.</summary>
        public static DbParameter P(object value)
        {
            if (value == null)
            {
                return new OleDbParameter { Value = DBNull.Value, OleDbType = OleDbType.VarChar };
            }
            if (value is int)
            {
                return new OleDbParameter { OleDbType = OleDbType.Integer, Value = value };
            }
            if (value is DateTime)
            {
                return new OleDbParameter { OleDbType = OleDbType.Date, Value = value };
            }
            if (value is bool)
            {
                return new OleDbParameter { OleDbType = OleDbType.Boolean, Value = value };
            }
            if (value is float)
            {
                return new OleDbParameter { OleDbType = OleDbType.Single, Value = value };
            }
            if (value is double)
            {
                return new OleDbParameter { OleDbType = OleDbType.Double, Value = value };
            }
            if (value is decimal)
            {
                return new OleDbParameter { OleDbType = OleDbType.Currency, Value = value };
            }
            if (value is long || value is short || value is byte)
            {
                return new OleDbParameter { OleDbType = OleDbType.Integer, Value = Convert.ToInt32(value) };
            }
            return new OleDbParameter { OleDbType = OleDbType.VarChar, Value = value };
        }

        /// <summary>Packs nullable int (foreign key) into a parameter.</summary>
        public static DbParameter PNullableId(int? value)
        {
            if (value == null)
            {
                return new OleDbParameter { OleDbType = OleDbType.Integer, Value = DBNull.Value };
            }
            return new OleDbParameter { OleDbType = OleDbType.Integer, Value = value.Value };
        }

        /// <summary>Executes a parameterized statement and returns affected rows.</summary>
        public static int ExecuteNonQuery(string sql, params DbParameter[] parameters)
        {
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                using (DbConnection connection = CreateConnection())
                using (DbCommand command = CreateCommand(sql, connection))
                {
                    AddParameters(command, parameters);
                    return command.ExecuteNonQuery();
                }
            }
            finally
            {
                QueryMonitor.Record(sql, watch.ElapsedMilliseconds);
            }
        }

        /// <summary>Executes a scalar query and returns the object value or null.</summary>
        public static object ExecuteScalar(string sql, params DbParameter[] parameters)
        {
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                using (DbConnection connection = CreateConnection())
                using (DbCommand command = CreateCommand(sql, connection))
                {
                    AddParameters(command, parameters);
                    object result = command.ExecuteScalar();
                    return result == DBNull.Value ? null : result;
                }
            }
            finally
            {
                QueryMonitor.Record(sql, watch.ElapsedMilliseconds);
            }
        }

        /// <summary>Executes a SELECT and maps each row with the supplied mapper.</summary>
        public static List<T> ReadList<T>(string sql, Func<DbDataReader, T> map, params DbParameter[] parameters)
        {
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                List<T> results = new List<T>();
                using (DbConnection connection = CreateConnection())
                using (DbCommand command = CreateCommand(sql, connection))
                {
                    AddParameters(command, parameters);
                    using (DbDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            results.Add(map(reader));
                        }
                    }
                }
                return results;
            }
            finally
            {
                QueryMonitor.Record(sql, watch.ElapsedMilliseconds);
            }
        }

        /// <summary>Reads a single row or returns default(T) when not found.</summary>
        public static T ReadOne<T>(string sql, Func<DbDataReader, T> map, params DbParameter[] parameters)
        {
            List<T> rows = ReadList(sql, map, parameters);
            if (rows.Count == 0)
            {
                return default(T);
            }
            return rows[0];
        }

        /// <summary>Counts rows of a filtered query.</summary>
        public static long Count(string sql, params DbParameter[] parameters)
        {
            object result = ExecuteScalar(sql, parameters);
            return result == null ? 0 : Convert.ToInt64(result);
        }

        /// <summary>Typed nullable DATE parameter (Jet DATETIME columns).</summary>
        public static DbParameter PDate(DateTime? value)
        {
            if (value == null)
            {
                return new OleDbParameter { OleDbType = OleDbType.Date, Value = DBNull.Value };
            }
            return new OleDbParameter { OleDbType = OleDbType.Date, Value = value.Value };
        }

        /// <summary>Typed required DATE parameter; throws when null (a NOT NULL column).</summary>
        public static DbParameter PDateRequired(DateTime? value)
        {
            if (value == null)
            {
                throw new InvalidOperationException("قيمة تاريخ إلزامية مفقودة.");
            }
            return new OleDbParameter { OleDbType = OleDbType.Date, Value = value.Value };
        }

        /// <summary>Typed nullable SINGLE parameter (Jet Single columns).</summary>
        public static DbParameter PSingle(float? value)
        {
            if (value == null)
            {
                return new OleDbParameter { OleDbType = OleDbType.Single, Value = DBNull.Value };
            }
            return new OleDbParameter { OleDbType = OleDbType.Single, Value = value.Value };
        }

        /// <summary>Typed nullable CURRENCY parameter (Jet Currency columns).</summary>
        public static DbParameter PCurrency(decimal? value)
        {
            if (value == null)
            {
                return new OleDbParameter { OleDbType = OleDbType.Currency, Value = DBNull.Value };
            }
            return new OleDbParameter { OleDbType = OleDbType.Currency, Value = value.Value };
        }

        /// <summary>Typed nullable BOOLEAN parameter (Jet YESNO columns).</summary>
        public static DbParameter PBool(bool? value)
        {
            if (value == null)
            {
                return new OleDbParameter { OleDbType = OleDbType.Boolean, Value = DBNull.Value };
            }
            return new OleDbParameter { OleDbType = OleDbType.Boolean, Value = value.Value };
        }

        /// <summary>Runs a scalar query inside an open transaction.</summary>
        public static object ExecuteScalarOn(DbConnection connection, DbTransaction transaction,
            string sql, params DbParameter[] parameters)
        {
            using (DbCommand command = CreateCommand(sql, connection, transaction))
            {
                if (parameters != null)
                {
                    BindParameters(command, parameters);
                }
                return command.ExecuteScalar();
            }
        }

        /// <summary>Runs a statement inside an open transaction and returns affected rows.</summary>
        public static int ExecuteNonQueryOn(DbConnection connection, DbTransaction transaction,
            string sql, params DbParameter[] parameters)
        {
            using (DbCommand command = CreateCommand(sql, connection, transaction))
            {
                if (parameters != null)
                {
                    BindParameters(command, parameters);
                }
                return command.ExecuteNonQuery();
            }
        }

        public static T ExecuteInTransaction<T>(Func<DbConnection, DbTransaction, T> work)
        {
            using (DbConnection connection = CreateConnection())
            {
                DbTransaction transaction = connection.BeginTransaction();
                try
                {
                    T result = work(connection, transaction);
                    transaction.Commit();
                    return result;
                }
                catch (Exception)
                {
                    try
                    {
                        transaction.Rollback();
                    }
                    catch (Exception rollbackError)
                    {
                        // Rollback of an already-broken Jet connection cannot be salvaged,
                        // but the failure must never be silent: it is logged here while the
                        // ORIGINAL exception is still rethrown to the caller below.
                        Logger.LogError(rollbackError, "Db transaction rollback");
                    }
                    throw;
                }
            }
        }

        /// <summary>Returns true when the database file physically exists.</summary>
        public static bool DatabaseFileExists()
        {
            return File.Exists(AppContext.DatabasePath);
        }

        /// <summary>Returns true when all core tables exist (used by DbInitializer).</summary>
        public static bool CoreTablesExist()
        {
            if (!DatabaseFileExists())
            {
                return false;
            }
            List<string> required = new List<string>();
            required.Add("Employees");
            required.Add("Attendance");
            required.Add("Shifts");
            required.Add("AppSettings");
            try
            {
                using (DbConnection connection = CreateConnection())
                {
                    DataTable tables = ((OleDbConnection)connection).GetOleDbSchemaTable(
                        OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
                    if (tables == null)
                    {
                        return false;
                    }
                    foreach (string tableName in required)
                    {
                        bool found = false;
                        foreach (DataRow row in tables.Rows)
                        {
                            if (string.Equals(Convert.ToString(row["TABLE_NAME"]), tableName, StringComparison.OrdinalIgnoreCase))
                            {
                                found = true;
                                break;
                            }
                        }
                        if (!found)
                        {
                            return false;
                        }
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }


        /// <summary>
        /// Adds a parameter to a command and returns it. Exists because the
        /// base DbParameterCollection.Add(object) returns an int index while
        /// the old OleDbParameterCollection.Add returned the parameter.
        /// </summary>
        public static DbParameter Add(DbCommand command, DbParameter parameter)
        {
            DbParameter added = Rehost(command, parameter, command.Parameters.Count);
            command.Parameters.Add(added);
            return added;
        }

        /// <summary>
        /// Binds a base-typed parameter array in order — the engine-native
        /// binding used by the executors and by callers that hold a command
        /// across several statements (demo-data seeding).
        /// </summary>
        public static void BindParameters(DbCommand command, DbParameter[] parameters)
        {
            if (parameters == null)
            {
                return;
            }
            foreach (DbParameter parameter in parameters)
            {
                command.Parameters.Add(Rehost(command, parameter, command.Parameters.Count));
            }
        }

        /// <summary>
        /// On PostgreSQL, values are re-hosted on engine-native parameters
        /// named @pN in add order (matching the translated placeholders); the
        /// returned parameter is the one actually attached, so later Value
        /// mutations still reach the command. Access adds the parameter as-is.
        /// </summary>
        private static DbParameter Rehost(DbCommand command, DbParameter source, int index)
        {
            if (!_postgreSqlActive)
            {
                return source;
            }
            DbParameter converted = command.CreateParameter();
            converted.ParameterName = "@p" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            converted.Value = source.Value == null ? DBNull.Value : source.Value;
            return converted;
        }

        private static void AddParameters(DbCommand command, DbParameter[] parameters)
        {
            BindParameters(command, parameters);
        }
    }
}
