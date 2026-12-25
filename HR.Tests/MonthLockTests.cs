using System;
using System.Collections.Generic;
using HR.BLL;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the general month-lock pure logic (MonthLockBLL): the
    /// zero-padded month key and the month-range expansion used by the
    /// EnforceOpen(from, to) guard. Database-touching paths are covered by the
    /// guard wiring itself; here only the deterministic helpers are verified.
    /// </summary>
    internal static class MonthLockTests
    {
        public static void RunAll()
        {
            TestRunner.Run("ML1: MonthKey zero-pads year and month", TestMonthKeyPadding);
            TestRunner.Run("ML2: MonthKeysBetween expands same-month, cross-month and reversed ranges", TestMonthKeysBetween);
            TestRunner.Run("ML3: MonthKeysBetween walks the year boundary December to January", TestYearBoundary);
        }

        private static void TestMonthKeyPadding()
        {
            Check.Equal("2026-03", MonthLockBLL.MonthKey(2026, 3), "single-digit month must zero-pad to 2026-03");
            Check.Equal("2026-12", MonthLockBLL.MonthKey(2026, 12), "two-digit month stays unchanged");
            Check.Equal("0999-01", MonthLockBLL.MonthKey(999, 1), "year must zero-pad to four digits");
        }

        private static void TestMonthKeysBetween()
        {
            DateTime from = new DateTime(2026, 3, 15);
            DateTime to = new DateTime(2026, 3, 16);

            List<string> sameMonth = MonthLockBLL.MonthKeysBetween(from, to);
            Check.Equal(1, sameMonth.Count, "a same-month range touches exactly one month key");
            Check.Equal("2026-03", sameMonth[0], "same-month range yields 2026-03");

            List<string> crossMonth = MonthLockBLL.MonthKeysBetween(new DateTime(2026, 11, 28), new DateTime(2027, 2, 3));
            Check.Equal(4, crossMonth.Count, "Nov 28 to Feb 3 touches four months");
            Check.Equal("2026-11", crossMonth[0], "first key is the start month");
            Check.Equal("2026-12", crossMonth[1], "second key is December");
            Check.Equal("2027-01", crossMonth[2], "third key is January");
            Check.Equal("2027-02", crossMonth[3], "last key is the end month");

            List<string> reversed = MonthLockBLL.MonthKeysBetween(to, from);
            Check.Equal(1, reversed.Count, "a reversed range is normalized, not empty");
            Check.Equal("2026-03", reversed[0], "reversed range yields the same single key");
        }

        private static void TestYearBoundary()
        {
            List<string> boundary = MonthLockBLL.MonthKeysBetween(new DateTime(2026, 12, 1), new DateTime(2027, 1, 31));
            Check.Equal(2, boundary.Count, "December to January touches exactly two months");
            Check.Equal("2026-12", boundary[0], "first key is December of the starting year");
            Check.Equal("2027-01", boundary[1], "second key is January with the year rolled over");
        }
    }
}
