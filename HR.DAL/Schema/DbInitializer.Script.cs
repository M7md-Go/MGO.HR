using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Text;
using ADOX;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.DAL
{
    public static partial class DbInitializer
    {
        /// <summary>Creates an empty Access 2002-2003 (Jet 4.0) file via ADOX.</summary>
        public static void CreateDatabaseFile(string databasePath)
        {
            if (File.Exists(databasePath))
            {
                return;
            }
            string folder = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            Catalog catalog = new CatalogClass();
            try
            {
                OleDbConnectionStringBuilder createBuilder = new OleDbConnectionStringBuilder();
                createBuilder.Provider = "Microsoft.Jet.OLEDB.4.0";
                createBuilder.DataSource = databasePath;
                createBuilder["Jet OLEDB:Engine Type"] = 5;
                try
                {
                    catalog.Create(createBuilder.ConnectionString);
                }
                catch (System.Runtime.InteropServices.COMException createError)
                {
                    throw new InvalidOperationException(
                        "فشل إنشاء ملف قاعدة البيانات في: " + databasePath +
                        " — تأكد من صلاحية الكتابة في المجلد ومن توفر محرك Jet OLEDB 4.0 (32-بت). التفصيل: " +
                        createError.Message, createError);
                }
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.ReleaseComObject(catalog);
            }
        }

        /// <summary>Reads the approved schema file, strips comments, executes every statement.</summary>
        public static void ExecuteSchemaScript(string databasePath)
        {
            string schemaPath = AppContext.SchemaPath;
            if (!File.Exists(schemaPath))
            {
                throw new FileNotFoundException("ملف مخطط قاعدة البيانات غير موجود: " + schemaPath);
            }
            List<string> statements = SplitStatements(File.ReadAllText(schemaPath, Encoding.UTF8));
            using (OleDbConnection connection = new OleDbConnection(Db.BuildConnectionString(databasePath)))
            {
                connection.Open();
                foreach (string statement in statements)
                {
                    using (OleDbCommand command = new OleDbCommand(statement, connection))
                    {
                        try
                        {
                            command.ExecuteNonQuery();
                        }
                        catch (OleDbException failure)
                        {
                            // Defensive repair path: Jet DDL has no IF NOT
                            // EXISTS, so a database that was partially created
                            // (aborted mid-script) aborts again on the first
                            // existing object. Skipping only "already exists"
                            // duplicates lets the script complete; any other
                            // failure is still fatal.
                            string failureMessage = failure.Message == null ? null : failure.Message;
                            if (failureMessage == null ||
                                failureMessage.IndexOf("already exists", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                throw;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>Splits the DDL file into executable statements (drops '--' comments).</summary>
        public static List<string> SplitStatements(string script)
        {
            List<string> statements = new List<string>();
            if (string.IsNullOrWhiteSpace(script))
            {
                return statements;
            }
            StringBuilder current = new StringBuilder();
            string[] lines = script.Replace("\r\n", "\n").Split('\n');
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("--"))
                {
                    continue;
                }
                current.AppendLine(line);
            }
            string[] parts = current.ToString().Split(';');
            foreach (string part in parts)
            {
                string statement = part.Trim();
                if (statement.Length > 0)
                {
                    statements.Add(statement);
                }
            }
            return statements;
        }
    }
}
