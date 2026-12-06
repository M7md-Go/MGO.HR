using System;
using HR.BLL;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the time-based licence pure logic (LicenseBLL): the
    /// yyyy-MM-dd invariant parser behind Sec.LicenseExpiry. An empty or
    /// unparsable value means "unlimited" so a missing/mistyped setting can
    /// never lock the client out; enforcement (login gate, FrmMain checks)
    /// depends on these semantics. Database-touching paths are covered by the
    /// wiring itself; here only the deterministic parser is verified.
    /// </summary>
    internal static class LicenseTests
    {
        public static void RunAll()
        {
            TestRunner.Run("LT1: ParseExpiry accepts a valid yyyy-MM-dd value", TestValidDate);
            TestRunner.Run("LT2: ParseExpiry treats empty/null/whitespace as unlimited", TestEmptyMeansUnlimited);
            TestRunner.Run("LT3: ParseExpiry rejects invalid formats", TestInvalidFormats);
            TestRunner.Run("LT4: ParseExpiry trims surrounding whitespace", TestWhitespaceTrimmed);
        }

        private static void TestValidDate()
        {
            DateTime? parsed = LicenseBLL.ParseExpiry("2027-01-01");
            Check.True(parsed != null, "a valid yyyy-MM-dd value parses to a date");
            Check.Equal(new DateTime(2027, 1, 1), parsed.Value, "parsed date is 2027-01-01");
        }

        private static void TestEmptyMeansUnlimited()
        {
            Check.True(LicenseBLL.ParseExpiry(null) == null, "null means unlimited");
            Check.True(LicenseBLL.ParseExpiry("") == null, "empty means unlimited");
            Check.True(LicenseBLL.ParseExpiry("   ") == null, "whitespace-only means unlimited");
        }

        private static void TestInvalidFormats()
        {
            Check.True(LicenseBLL.ParseExpiry("2027/01/01") == null, "slash separators are rejected");
            Check.True(LicenseBLL.ParseExpiry("01-01-2027") == null, "day-first ordering is rejected");
            Check.True(LicenseBLL.ParseExpiry("not-a-date") == null, "non-date text is rejected");
            Check.True(LicenseBLL.ParseExpiry("2027-13-01") == null, "month 13 is rejected");
        }

        private static void TestWhitespaceTrimmed()
        {
            DateTime? parsed = LicenseBLL.ParseExpiry("  2027-06-30  ");
            Check.True(parsed != null, "surrounding whitespace is trimmed before parsing");
            Check.Equal(new DateTime(2027, 6, 30), parsed.Value, "trimmed value parses to 2027-06-30");
        }
    }
}
