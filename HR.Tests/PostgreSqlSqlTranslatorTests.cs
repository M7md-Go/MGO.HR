using System;
using System.Data.Common;
using System.Data.OleDb;
using HR.DAL;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the M8 runtime SQL translation: the repositories keep
    /// writing Access-dialect SQL and PostgreSqlSqlTranslator converts every
    /// Access-only construct to PostgreSQL — outside string literals, with a
    /// loud failure when something untranslatable remains.
    /// </summary>
    internal static class PostgreSqlSqlTranslatorTests
    {
        public static void RunAll()
        {
            TestRunner.Run("DB29: positional ? becomes ordered @pN markers", TestPlaceholderNumbering);
            TestRunner.Run("DB30: string literals are never translated", TestLiteralsUntouched);
            TestRunner.Run("DB31: brackets, @@IDENTITY and Now() translate", TestBracketsIdentityNow);
            TestRunner.Run("DB32: SELECT TOP n becomes trailing LIMIT n", TestTopToLimit);
            TestRunner.Run("DB33: True/False literals translate", TestBooleanLiterals);
            TestRunner.Run("DB34: untranslatable Access constructs fail loudly", TestLoudFailure);
            TestRunner.Run("DB35: Db engine activation routes translation", TestEngineActivation);
            TestRunner.Run("DB36: bracketed identifiers fold to the schema's lowercase catalog names", TestBracketLowercase);
        }

        private static void TestPlaceholderNumbering()
        {
            string translated = PostgreSqlSqlTranslator.ToPostgreSql(
                "INSERT INTO ScheduleDetails (ScheduleId, EmployeeId, DayNumber, ShiftId) VALUES (?, ?, ?, ?)");
            Check.Equal(
                "INSERT INTO ScheduleDetails (ScheduleId, EmployeeId, DayNumber, ShiftId) VALUES (@p0, @p1, @p2, @p3)",
                translated, "four placeholders numbered in order");

            string split = PostgreSqlSqlTranslator.ToPostgreSql(
                "SELECT AttendanceId FROM Attendance WHERE EmployeeId = ? AND AttDate = ?");
            Check.True(split.Contains("@p0") && split.Contains("@p1"), "numbering continues across the statement");
            Check.True(!split.Contains("?"), "no positional marker survives");
        }

        private static void TestLiteralsUntouched()
        {
            string translated = PostgreSqlSqlTranslator.ToPostgreSql(
                "UPDATE T SET Status = 'Open?' WHERE Note = 'it''s Now() ?' AND CreatedAt = Now()");
            Check.True(translated.Contains("'Open?'"), "literal containing ? untouched");
            Check.True(translated.Contains("'it''s Now() ?'"), "escaped literal kept verbatim");
            Check.True(translated.Contains("CreatedAt = now()"), "Now() outside literals translated");
        }

        private static void TestBracketsIdentityNow()
        {
            // The PostgreSQL schema is generated unquoted (all identifiers
            // folded to lowercase), so a case-preserving quoted identifier
            // would never match the real catalog — the translation must
            // lowercase bracketed identifiers (DB36).
            Check.Equal("SELECT \"employeeid\" FROM \"attendanceexceptions\"",
                PostgreSqlSqlTranslator.ToPostgreSql("SELECT [EmployeeId] FROM [AttendanceExceptions]"),
                "bracketed identifiers become lowercase quoted identifiers matching the generated schema");

            Check.True(PostgreSqlSqlTranslator.ToPostgreSql("select @@identity").EndsWith("LASTVAL()"),
                "identity token is case-insensitive");

            Check.True(PostgreSqlSqlTranslator.ToPostgreSql("VALUES (Now())").Contains("now()"),
                "Now() becomes now()");
        }

        private static void TestBracketLowercase()
        {
            Check.Equal("SELECT * FROM " + "\"attendancedetails\" WHERE \"daynumber\" = @p0",
                PostgreSqlSqlTranslator.ToPostgreSql("SELECT * FROM [AttendanceDetails] WHERE [DayNumber] = ?"),
                "mixed-case bracketed identifiers become lowercase quoted identifiers");

            Check.True(!PostgreSqlSqlTranslator.ToPostgreSql("SELECT [ShiftId] FROM [Shifts]").Contains("\"ShiftId\""),
                "no case-preserving quoted identifier survives the translation");
        }

        private static void TestTopToLimit()
        {
            Check.Equal("SELECT PenaltyId FROM Penalties ORDER BY CreatedAt LIMIT 5",
                PostgreSqlSqlTranslator.ToPostgreSql("SELECT TOP 5 PenaltyId FROM Penalties ORDER BY CreatedAt"),
                "TOP moves to trailing LIMIT");

            Check.Equal("SELECT DISTINCT BranchId FROM Branches LIMIT 10;",
                PostgreSqlSqlTranslator.ToPostgreSql("SELECT DISTINCT TOP 10 BranchId FROM Branches;"),
                "DISTINCT TOP keeps the trailing semicolon after LIMIT");
        }

        private static void TestBooleanLiterals()
        {
            Check.Equal("SELECT COUNT(*) FROM PublicHolidays WHERE IsRecurring = FALSE AND HolidayDate = @p0",
                PostgreSqlSqlTranslator.ToPostgreSql(
                    "SELECT COUNT(*) FROM PublicHolidays WHERE IsRecurring = False AND HolidayDate = ?"),
                "Access False literal becomes FALSE");

            Check.Equal("INSERT INTO Roles (RoleName, IsAdmin) VALUES (@p0, TRUE)",
                PostgreSqlSqlTranslator.ToPostgreSql("INSERT INTO Roles (RoleName, IsAdmin) VALUES (?, True)"),
                "Access True literal becomes TRUE");
        }

        private static void TestLoudFailure()
        {
            try
            {
                PostgreSqlSqlTranslator.ToPostgreSql("SELECT IIf(A = 1, B, C) FROM T");
                Check.True(false, "IIf must be rejected, never half-translated");
            }
            catch (InvalidOperationException)
            {
                Check.True(true, "untranslatable Access construct throws with Arabic guidance");
            }
        }

        private static void TestEngineActivation()
        {
            try
            {
                Db.Activate(null);
                Check.True(!Db.IsPostgreSqlActive, "no saved configuration keeps the Access path");

                DatabaseConfiguration access = new DatabaseConfiguration();
                access.Engine = DatabaseEngine.Access;
                access.MdbPath = "C:\\Data\\ModernTime.mdb";
                Db.Activate(access);
                Check.True(!Db.IsPostgreSqlActive, "Access configuration keeps the Jet path");

                DatabaseConfiguration pg = new DatabaseConfiguration();
                pg.Engine = DatabaseEngine.PostgreSqlNetwork;
                pg.Host = "10.0.0.5";
                pg.Port = 5432;
                pg.DatabaseName = "moderntime";
                pg.Username = "moderntime_app";
                pg.EncryptedPassword = ProtectedConfig.Protect("Vault#2024");
                pg.SslMode = "Prefer";
                pg.TimeoutSeconds = 15;
                Db.Activate(pg);
                Check.True(Db.IsPostgreSqlActive, "PostgreSQL configuration activates the translator");

                using (DbCommand command = new OleDbConnection().CreateCommand())
                {
                    Db.SetCommandText(command, "SELECT [UserId] FROM Users WHERE Username = ? AND Now() > ?");
                    Check.Equal("SELECT \"UserId\" FROM Users WHERE Username = @p0 AND now() > @p1",
                        command.CommandText, "SetCommandText translates while PostgreSQL is active");
                }

                Db.Activate(null);
                using (DbCommand command = new OleDbConnection().CreateCommand())
                {
                    Db.SetCommandText(command, "SELECT [UserId] FROM Users");
                    Check.Equal("SELECT [UserId] FROM Users", command.CommandText,
                        "deactivation restores the verbatim Access path");
                }
            }
            finally
            {
                Db.Activate(null);
            }
        }

    }
}
