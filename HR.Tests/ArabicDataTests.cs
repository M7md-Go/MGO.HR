using System.Collections.Generic;
using HR.DAL;

namespace HR.Tests
{
    /// <summary>
    /// Phase 8 (Testing and Stabilization) - pure regression pins for the
    /// surfaces the integration tests cannot reach without a live database:
    /// Arabic data (the system's primary data language) flowing through the
    /// SQL translator, identifier quoting, DPAPI secrets and migration
    /// metadata, plus the schema-script splitter edges (CRLF endings and
    /// unterminated trailing statements). Every assertion is pure - no
    /// database, no file system, no session state.
    /// Arabic literals use \uXXXX escapes so the source stays ASCII-safe.
    /// </summary>
    internal static class ArabicDataTests
    {
        public static void RunAll()
        {
            TestRunner.Run("AR1: Arabic literals and identifiers survive translation and quoting", TestArabicSqlSurfaces);
            TestRunner.Run("AR2: Arabic secrets and migration metadata roundtrip", TestArabicConfigAndMigrations);
            TestRunner.Run("AR3: schema script splitter handles CRLF, Arabic comments and trailing statements", TestSplitterEdges);
        }

        private static void TestArabicSqlSurfaces()
        {
            // Arabic literal inside SQL: the translator must keep it verbatim,
            // must NOT number the ? inside the literal, and must still number
            // the parameter placeholder outside it.
            string translated = PostgreSqlSqlTranslator.ToPostgreSql(
                "UPDATE Employees SET Notes = '\u0623\u062c\u0627\u0632\u0629 ? Now()' WHERE Id = ?");
            Check.True(translated.Contains("'\u0623\u062c\u0627\u0632\u0629 ? Now()'"),
                "Arabic literal containing ? and Now() kept verbatim");
            Check.True(translated.Contains("Id = @p0"),
                "placeholder outside the Arabic literal still numbered");

            // Arabic identifiers quoted per engine.
            Check.Equal("[\u0627\u0644\u0645\u0648\u0637\u0641\u0648\u0646]",
                new AccessDialect().QuoteIdentifier("\u0627\u0644\u0645\u0648\u0637\u0641\u0648\u0646"),
                "Arabic identifier bracket-quoted for Access");
            Check.Equal("\"\u0627\u0644\u0645\u0648\u0637\u0641\u0648\u0646\"",
                new PostgreSqlDialect().QuoteIdentifier("\u0627\u0644\u0645\u0648\u0637\u0641\u0648\u0646"),
                "Arabic identifier double-quoted for PostgreSQL");
            Check.Equal("\"\u0645\u0644\u0627\u062d\u0638\u0629\"\"x\"",
                new PostgreSqlDialect().QuoteIdentifier("\u0645\u0644\u0627\u062d\u0638\u0629\"x"),
                "embedded quote inside an Arabic identifier doubled for PostgreSQL");
        }

        private static void TestArabicConfigAndMigrations()
        {
            // DPAPI roundtrip with an Arabic secret (UTF-8 through Protect/Unprotect).
            string cipher = ProtectedConfig.Protect("\u0645\u0631\u062d\u0628\u0627 2026");
            Check.True(cipher.Length > 0 && cipher != "\u0645\u0631\u062d\u0628\u0627 2026",
                "Arabic secret produced a non-plaintext cipher");
            Check.Equal("\u0645\u0631\u062d\u0628\u0627 2026", ProtectedConfig.Unprotect(cipher),
                "Arabic secret roundtrips through DPAPI");

            // Migration metadata: Arabic description is trimmed, statements kept.
            SchemaMigration migration = new SchemaMigration(7,
                "  \u062a\u0631\u062d\u064a\u0644 \u0627\u0644\u0625\u062c\u0627\u0632\u0627\u062a  ",
                new string[] { "SELECT 7;" });
            Check.Equal("\u062a\u0631\u062d\u064a\u0644 \u0627\u0644\u0625\u062c\u0627\u0632\u0627\u062a", migration.Description,
                "Arabic description trimmed");
            Check.Equal("SELECT 7;", migration.Statements[0], "statement list unchanged");

            // Planner duplicate rejection message is Arabic and contains the version.
            MigrationPlan duplicates = SchemaMigrationPlanner.Plan(
                new List<SchemaMigration>(new SchemaMigration[]
                {
                    new SchemaMigration(1, "a", new string[] { "SELECT 1;" }),
                    new SchemaMigration(2, "b", new string[] { "SELECT 2;" }),
                    new SchemaMigration(2, "c", new string[] { "SELECT 2;" })
                }),
                new int[0]);
            Check.True(!duplicates.IsValid && duplicates.Errors[0].Contains("\u0645\u0643\u0631\u0631\u0629"),
                "duplicate-version error message is Arabic and names the version");
        }

        private static void TestSplitterEdges()
        {
            // CRLF line endings (the real schema file is read on Windows).
            List<string> crlf = DbInitializer.SplitStatements(
                "CREATE TABLE A (Id LONG);\r\n-- \u062a\u0639\u0644\u064a\u0642 \u0639\u0631\u0628\u064a\r\nINSERT INTO A VALUES (1);\r\n");
            Check.True(crlf.Count == 2, "CRLF script yields two statements, Arabic comment dropped");
            Check.Equal("CREATE TABLE A (Id LONG)", crlf[0], "CRLF statement trimmed cleanly");

            // A trailing statement without a final semicolon is still kept.
            List<string> unterminated = DbInitializer.SplitStatements("CREATE TABLE B (Id LONG)");
            Check.True(unterminated.Count == 1 && unterminated[0] == "CREATE TABLE B (Id LONG)",
                "statement without a trailing semicolon is kept");

            // Comment-only and empty scripts produce zero statements.
            Check.True(DbInitializer.SplitStatements("-- \u0623\u062c\u0627\u0632\u0629\n-- \u0639\u0637\u0644\u0629\n").Count == 0,
                "comment-only script yields zero statements");
            Check.True(DbInitializer.SplitStatements("   \n\t\r\n").Count == 0,
                "whitespace-only script yields zero statements");
            Check.True(DbInitializer.SplitStatements(null).Count == 0, "null script yields zero statements");
        }
    }
}
