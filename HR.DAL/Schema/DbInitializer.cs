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
    /// <summary>
    /// Creates the .mdb file and applies Database/ModernTime_Schema.sql exactly as approved
    /// in the Phase 1 design. Statements are split on ';' and executed sequentially.
    /// </summary>
    public static partial class DbInitializer
    {
        /// <summary>
        /// Ensures the database file and full schema exist.
        /// Safe to call at every application start; creation happens only once.
        /// </summary>
        public static void EnsureInitialized()
        {
            string databasePath = AppContext.DatabasePath;
            if (!Db.CoreTablesExist())
            {
                CreateDatabaseFile(databasePath);
                ExecuteSchemaScript(databasePath);
                return;
            }
            ApplySchemaUpgrades(databasePath);
        }
    }
}
