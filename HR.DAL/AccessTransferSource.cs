using System;
using System.Data;
using System.Data.OleDb;
using System.IO;

namespace HR.DAL
{
    /// <summary>
    /// Read-only OleDb source for the Access → PostgreSQL data-transfer tool
    /// (M5). Like Db itself, this is one of the Access-confined files: OleDb
    /// types never leave the class — callers receive DataTables and base-type
    /// results only, so the DAL surface test (no OleDb in BLL/UI) stays valid.
    /// </summary>
    public class AccessTransferSource : IDisposable
    {
        private readonly string _connectionString;
        private OleDbConnection _connection;

        public AccessTransferSource(string mdbPath)
        {
            if (string.IsNullOrWhiteSpace(mdbPath) || !File.Exists(mdbPath))
            {
                throw new ArgumentException(
                    "\u0645\u0644\u0641 \u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a Access \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f: " + (mdbPath ?? string.Empty));
            }
            _connectionString = Db.BuildConnectionString(mdbPath);
        }

        /// <summary>Case-insensitive existence check against the Jet schema catalog.</summary>
        public bool TableExists(string tableName)
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                throw new ArgumentException(
                    "\u0627\u0633\u0645 \u0627\u0644\u062c\u062f\u0648\u0644 \u0645\u0637\u0644\u0648\u0628.");
            }
            EnsureOpen();
            DataTable schema = _connection.GetOleDbSchemaTable(
                OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
            if (schema == null)
            {
                return false;
            }
            foreach (DataRow row in schema.Rows)
            {
                if (string.Equals(Convert.ToString(row["TABLE_NAME"]), tableName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Reads a whole table into a DataTable (ordinal-safe, engine-neutral shape).</summary>
        public DataTable ReadTable(string tableName)
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                throw new ArgumentException(
                    "\u0627\u0633\u0645 \u0627\u0644\u062c\u062f\u0648\u0644 \u0645\u0637\u0644\u0648\u0628.");
            }
            EnsureOpen();
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(
                "SELECT * FROM " + tableName, _connection))
            {
                DataTable table = new DataTable(tableName);
                adapter.Fill(table);
                return table;
            }
        }

        public void Dispose()
        {
            if (_connection != null)
            {
                try
                {
                    _connection.Dispose();
                }
                finally
                {
                    _connection = null;
                }
            }
        }

        private void EnsureOpen()
        {
            if (_connection == null)
            {
                _connection = new OleDbConnection(_connectionString);
            }
            if (_connection.State != ConnectionState.Open)
            {
                _connection.Open();
            }
        }
    }
}
