using System;
using System.Collections.Generic;
using HR.BLL.LeaveEngine;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the central leave-calculation engine (HR.BLL.LeaveEngine) -
    /// pure logic, no database. Covers the documented rules: ordinary leave
    /// day classification with the decisive shift-rest rejection, casual leave
    /// entitlement cap with rest/holiday exclusion, all six rounding modes,
    /// the annual entitlement with part-time ratios / anti-double-count /
    /// maternity-hajj exemption, the 360-day sick cycle with slab splitting,
    /// carry-forward cap and the hourly-permission modes A/B.
    /// </summary>
    internal static class LeaveEngineTests
    {
        public static void RunAll()
        {
            // --- ordinary leave (rule 7) ---
            TestRunner.Run("LV1: ordinary - work days deduct 1 each", TestOrdinaryWorkDays);
            TestRunner.Run("LV2: ordinary - weekly rest without shift deducts 1", TestOrdinaryRestNoShift);
            TestRunner.Run("LV3: ordinary - rest WITH shift rejects the whole request", TestOrdinaryRestWithShiftRejected);
            TestRunner.Run("LV4: ordinary - official holiday without shift deducts 0", TestOrdinaryHolidayExcluded);
            TestRunner.Run("LV5: ordinary - holiday WITH shift rejects the whole request", TestOrdinaryHolidayWithShiftRejected);
            TestRunner.Run("LV6: ordinary - full breakdown counters across a mixed period", TestOrdinaryBreakdown);
            TestRunner.Run("LV7: ordinary - policy can keep holidays deductible", TestOrdinaryHolidayPolicyOff);
            TestRunner.Run("LV8: ordinary - period crossing months/fiscal years keeps calendar length", TestOrdinaryCrossPeriod);
            // --- casual leave (rule 8) ---
            TestRunner.Run("LV9: casual - 3 calendar days with a holiday cost 2 entitled days", TestCasualHolidayExcluded);
            TestRunner.Run("LV10: casual - weekly rests never count", TestCasualRestExcluded);
            TestRunner.Run("LV11: casual - above the per-request maximum the request is rejected", TestCasualMaxEnforced);
            // --- rounding (rule 6.4) ---
            TestRunner.Run("LV12: rounding - all six modes behave as specified", TestRoundingModes);
            // --- annual entitlement (rules 6 + 11) ---
            TestRunner.Run("LV13: entitlement - full-time full year earns the base balance", TestEntitlementFullTime);
            TestRunner.Run("LV14: entitlement - part-time 65 percent segment earns proportionally", TestEntitlementPartTime);
            TestRunner.Run("LV15: entitlement - non-entitlement period reduces, overlaps merged once", TestEntitlementAntiDoubleCount);
            TestRunner.Run("LV16: entitlement - maternity/hajj are exempt and never reduce", TestEntitlementExempt);
            // --- sick cycle (rule 9) ---
            TestRunner.Run("LV17: sick - first 90 days at 100 percent", TestSickFirstSlab);
            TestRunner.Run("LV18: sick - a request crossing a slab splits automatically", TestSickSlabSplit);
            TestRunner.Run("LV19: sick - third slab pay depends on the age limit", TestSickAgeRule);
            TestRunner.Run("LV20: sick - exhausted cycle rejects and a new cycle renews 3 years later", TestSickCycleRenewal);
            // --- carry forward (rule 5.5) ---
            TestRunner.Run("LV21: carry-forward - capped carry with the surplus expired", TestCarryForwardCap);
            TestRunner.Run("LV22: carry-forward - disabled policy expires everything", TestCarryForwardDisabled);
            // --- permissions (rule 12) ---
            TestRunner.Run("LV23: permissions - duration bounds enforced", TestPermissionBounds);
            TestRunner.Run("LV24: permissions - max 3 per month", TestPermissionMonthlyCap);
            TestRunner.Run("LV25: permissions - Mode A deducts on the first permission only", TestPermissionModeA);
            TestRunner.Run("LV26: permissions - Mode B deducts one day per crossed 6h pool", TestPermissionModeB);
        }

        // ---- helpers -------------------------------------------------------

        private static LeaveDayInput Work(int y, int m, int d)
        {
            LeaveDayInput input = new LeaveDayInput();
            input.Date = new DateTime(y, m, d);
            input.HasWorkShift = true;
            input.ShiftCode = "M";
            input.ShiftHours = 8m;
            input.IsRestDayOfWeek = false;
            return input;
        }

        private static LeaveDayInput Rest(int y, int m, int d)
        {
            LeaveDayInput input = new LeaveDayInput();
            input.Date = new DateTime(y, m, d);
            input.HasWorkShift = false;
            input.ShiftCode = "FR";
            input.IsRestDayOfWeek = true;
            return input;
        }

        private static LeaveDayInput RestWithShift(int y, int m, int d)
        {
            LeaveDayInput input = Rest(y, m, d);
            input.HasWorkShift = true;
            input.ShiftCode = "M";
            input.ShiftHours = 8m;
            return input;
        }

        private static LeaveDayInput Holiday(int y, int m, int d)
        {
            LeaveDayInput input = Rest(y, m, d);
            input.IsPublicHoliday = true;
            input.HolidayName = "holiday";
            return input;
        }

        private static LeaveDayInput HolidayWithShift(int y, int m, int d)
        {
            LeaveDayInput input = Work(y, m, d);
            input.IsPublicHoliday = true;
            input.HolidayName = "holiday";
            return input;
        }

        private static List<LeaveDayInput> Range(int y, int m, int d1, int d2)
        {
            List<LeaveDayInput> days = new List<LeaveDayInput>();
            for (int d = d1; d <= d2; d++) { days.Add(Work(y, m, d)); }
            return days;
        }

        // ---- ordinary ------------------------------------------------------

        private static void TestOrdinaryWorkDays()
        {
            OrdinaryLeaveResult r = OrdinaryLeaveCalculator.Calculate(Range(2026, 12, 14, 18), new LeavePolicy());
            Check.True(r.Allowed, "five plain work days must be allowed");
            Check.Equal(5m, r.DeductedDays, "five work days must deduct 5");
            Check.Equal(5, r.CalendarDays, "calendar days = 5");
            Check.Equal(5, r.WorkDays, "work days counter = 5");
        }

        private static void TestOrdinaryRestNoShift()
        {
            List<LeaveDayInput> days = new List<LeaveDayInput>();
            days.Add(Work(2026, 12, 16));
            days.Add(Rest(2026, 12, 17));
            days.Add(Work(2026, 12, 18));
            OrdinaryLeaveResult r = OrdinaryLeaveCalculator.Calculate(days, new LeavePolicy());
            Check.True(r.Allowed, "rest without shift must NOT reject");
            Check.Equal(3m, r.DeductedDays, "work + rest + work = 3 deducted days");
            Check.Equal(1, r.WeeklyRestDays, "rest counter = 1");
        }

        private static void TestOrdinaryRestWithShiftRejected()
        {
            List<LeaveDayInput> days = Range(2026, 12, 16, 18);
            days.Add(RestWithShift(2026, 12, 19));
            OrdinaryLeaveResult r = OrdinaryLeaveCalculator.Calculate(days, new LeavePolicy());
            Check.True(!r.Allowed, "a rest day carrying a shift must reject the WHOLE request");
            Check.Equal(0m, r.DeductedDays, "a rejected request deducts nothing");
            Check.True(!string.IsNullOrEmpty(r.RejectReason), "a reject reason must be produced");
            Check.True(r.RejectReason.IndexOf("2026-12-19", StringComparison.Ordinal) >= 0,
                "the reject reason must list the offending date");
        }

        private static void TestOrdinaryHolidayExcluded()
        {
            List<LeaveDayInput> days = new List<LeaveDayInput>();
            days.Add(Work(2026, 12, 16));
            days.Add(Holiday(2026, 12, 17));
            days.Add(Work(2026, 12, 18));
            OrdinaryLeaveResult r = OrdinaryLeaveCalculator.Calculate(days, new LeavePolicy());
            Check.True(r.Allowed, "a holiday without a shift must not reject");
            Check.Equal(2m, r.DeductedDays, "the holiday is excluded: only 2 deducted");
            Check.Equal(1, r.HolidayDays, "holiday counter = 1");
        }

        private static void TestOrdinaryHolidayWithShiftRejected()
        {
            List<LeaveDayInput> days = Range(2026, 12, 16, 17);
            days.Add(HolidayWithShift(2026, 12, 18));
            OrdinaryLeaveResult r = OrdinaryLeaveCalculator.Calculate(days, new LeavePolicy());
            Check.True(!r.Allowed, "a holiday carrying a shift must reject the whole request");
            Check.True(r.RejectReason.IndexOf("2026-12-18", StringComparison.Ordinal) >= 0,
                "the reject reason must list the holiday date");
        }

        private static void TestOrdinaryBreakdown()
        {
            List<LeaveDayInput> days = new List<LeaveDayInput>();
            days.Add(Work(2026, 12, 16));
            days.Add(Rest(2026, 12, 17));
            days.Add(Holiday(2026, 12, 18));
            days.Add(Work(2026, 12, 19));
            OrdinaryLeaveResult r = OrdinaryLeaveCalculator.Calculate(days, new LeavePolicy());
            Check.Equal(4, r.CalendarDays, "calendar = 4");
            Check.Equal(2, r.WorkDays, "work = 2");
            Check.Equal(1, r.WeeklyRestDays, "rest = 1");
            Check.Equal(1, r.HolidayDays, "holiday = 1");
            Check.Equal(3m, r.DeductedDays, "2 work + 1 rest = 3 deducted");
            Check.True(!string.IsNullOrEmpty(r.PolicySnapshot), "the policy snapshot must be captured");
        }

        private static void TestOrdinaryHolidayPolicyOff()
        {
            LeavePolicy policy = new LeavePolicy();
            policy.OrdinaryHolidayExcluded = false;
            List<LeaveDayInput> days = new List<LeaveDayInput>();
            days.Add(Holiday(2026, 12, 17));
            OrdinaryLeaveResult r = OrdinaryLeaveCalculator.Calculate(days, policy);
            Check.Equal(1m, r.DeductedDays, "with the exclusion off, a holiday deducts 1");
        }

        private static void TestOrdinaryCrossPeriod()
        {
            // 2026-12-28 .. 2027-01-03 = 7 calendar days crossing the year boundary
            List<LeaveDayInput> days = new List<LeaveDayInput>();
            days.AddRange(Range(2026, 12, 28, 31));
            days.AddRange(Range(2027, 1, 1, 3));
            OrdinaryLeaveResult r = OrdinaryLeaveCalculator.Calculate(days, new LeavePolicy());
            Check.Equal(7, r.CalendarDays, "a cross-year period keeps its calendar length");
            Check.Equal(7m, r.DeductedDays, "all seven days are work days -> 7");
        }

        // ---- casual --------------------------------------------------------

        private static void TestCasualHolidayExcluded()
        {
            List<LeaveDayInput> days = new List<LeaveDayInput>();
            days.Add(Work(2026, 12, 16));
            days.Add(Holiday(2026, 12, 17));
            days.Add(Work(2026, 12, 18));
            CasualLeaveResult r = CasualLeaveCalculator.Calculate(days, new LeavePolicy());
            Check.True(r.Allowed, "2 entitled days inside the max must be allowed");
            Check.Equal(2m, r.EntitledDays, "the holiday never counts for casual leave");
            Check.Equal(3, r.CalendarDays, "calendar = 3");
            Check.Equal(1, r.ExcludedHolidayDays, "one excluded holiday");
        }

        private static void TestCasualRestExcluded()
        {
            List<LeaveDayInput> days = new List<LeaveDayInput>();
            days.Add(Work(2026, 12, 16));
            days.Add(Rest(2026, 12, 17));
            days.Add(Rest(2026, 12, 18));
            CasualLeaveResult r = CasualLeaveCalculator.Calculate(days, new LeavePolicy());
            Check.Equal(1m, r.EntitledDays, "rests never count: only 1 entitled day");
            Check.Equal(2, r.ExcludedRestDays, "two excluded rests");
        }

        private static void TestCasualMaxEnforced()
        {
            CasualLeaveResult r = CasualLeaveCalculator.Calculate(Range(2026, 12, 16, 18), new LeavePolicy());
            Check.True(!r.Allowed, "3 entitled days exceed the default max of 2");
            Check.Equal(0m, r.EntitledDays, "a rejected casual request consumes nothing");
            Check.True(r.RejectReason.IndexOf("2", StringComparison.Ordinal) >= 0,
                "the reject reason must show the configured maximum");
        }

        // ---- rounding ------------------------------------------------------

        private static void TestRoundingModes()
        {
            Check.Equal(7.5m, Rounding.Apply(7.3m, DayRounding.NearestHalf), "nearest half rounds 7.3 to 7.5");
            Check.Equal(7.5m, Rounding.Apply(7.4m, DayRounding.NearestHalf), "7.4 rounds to 7.5");
            Check.Equal(7.25m, Rounding.Apply(7.3m, DayRounding.NearestQuarter), "nearest quarter");
            Check.Equal(7m, Rounding.Apply(7.4m, DayRounding.NearestDay), "nearest day rounds 7.4 to 7");
            Check.Equal(8m, Rounding.Apply(7.1m, DayRounding.Ceiling), "ceiling");
            Check.Equal(7m, Rounding.Apply(7.9m, DayRounding.Floor), "floor");
            Check.Equal(7.3m, Rounding.Apply(7.3m, DayRounding.KeepFraction), "keep fraction is identity");
        }

        // ---- entitlement ---------------------------------------------------

        private static void TestEntitlementFullTime()
        {
            EntitlementResult r = EntitlementCalculator.Calculate(
                new DateTime(2026, 7, 1), new DateTime(2027, 6, 30), 30m, 5m,
                new List<EntitlementPeriodInput>(), new LeavePolicy());
            Check.Equal(365, r.FiscalDays, "fiscal year 2026 has 365 days");
            Check.Equal(30m, r.OrdinaryEntitlement, "full-time full-year ordinary = base");
            Check.Equal(5m, r.CasualEntitlement, "full-time full-year casual = base");
        }

        private static void TestEntitlementPartTime()
        {
            List<EntitlementPeriodInput> periods = new List<EntitlementPeriodInput>();
            EntitlementPeriodInput pt = new EntitlementPeriodInput();
            pt.StartDate = new DateTime(2026, 7, 1);
            pt.EndDate = new DateTime(2026, 9, 29);   // 91 days
            pt.OrdinaryRatio = 0.65m;
            pt.CasualRatio = 0.65m;
            pt.Reason = "part-time";
            periods.Add(pt);
            EntitlementResult r = EntitlementCalculator.Calculate(
                new DateTime(2026, 7, 1), new DateTime(2027, 6, 30), 30m, 5m, periods, new LeavePolicy());
            decimal expected = 30m * (274m / 365m) + 30m * (91m / 365m) * 0.65m;
            Check.True(Math.Abs(r.OrdinaryEntitlement - expected) < 0.0001m,
                "entitlement = base x sum(days/fiscal x ratio): expected " + expected + " got " + r.OrdinaryEntitlement);
        }

        private static void TestEntitlementAntiDoubleCount()
        {
            // two OVERLAPPING non-entitlement declarations covering the same days
            List<EntitlementPeriodInput> periods = new List<EntitlementPeriodInput>();
            EntitlementPeriodInput a = new EntitlementPeriodInput();
            a.StartDate = new DateTime(2026, 7, 1);
            a.EndDate = new DateTime(2026, 7, 30);   // 30 days
            a.OrdinaryRatio = 0m;
            a.CasualRatio = 0m;
            a.Reason = "unpaid A";
            periods.Add(a);
            EntitlementPeriodInput b = new EntitlementPeriodInput();
            b.StartDate = new DateTime(2026, 7, 20);
            b.EndDate = new DateTime(2026, 8, 18);   // overlaps 11 days with a
            b.OrdinaryRatio = 0m;
            b.CasualRatio = 0m;
            b.Reason = "unpaid B";
            periods.Add(b);
            EntitlementResult r = EntitlementCalculator.Calculate(
                new DateTime(2026, 7, 1), new DateTime(2027, 6, 30), 30m, 5m, periods, new LeavePolicy());
            // 49 DISTINCT non-entitlement days only (30 + 30 - 11 overlap days
            // counted ONCE): 365 - 49 = 316 entitled days
            decimal expected = 30m * (316m / 365m);
            Check.True(Math.Abs(r.OrdinaryEntitlement - expected) < 0.0001m,
                "overlapping non-entitlement days are counted once (expected " + expected + " got " + r.OrdinaryEntitlement + ")");
        }

        private static void TestEntitlementExempt()
        {
            // a 4-month maternity period declared with ratio 0 must NOT reduce
            List<EntitlementPeriodInput> periods = new List<EntitlementPeriodInput>();
            EntitlementPeriodInput m = new EntitlementPeriodInput();
            m.StartDate = new DateTime(2026, 7, 1);
            m.EndDate = new DateTime(2026, 10, 28);
            m.OrdinaryRatio = 0m;
            m.CasualRatio = 0m;
            m.Reason = "maternity";
            m.ExemptFromReduction = true;
            periods.Add(m);
            EntitlementResult r = EntitlementCalculator.Calculate(
                new DateTime(2026, 7, 1), new DateTime(2027, 6, 30), 30m, 5m, periods, new LeavePolicy());
            Check.Equal(30m, r.OrdinaryEntitlement, "maternity never reduces the entitlement");
            Check.True(r.Notes.Count > 0, "the exemption must be noted in the result");
        }

        // ---- sick ----------------------------------------------------------

        private static void TestSickFirstSlab()
        {
            SickCycleResult r = SickCycleCalculator.Calculate(
                new DateTime(2020, 1, 1), new DateTime(2026, 7, 1), 0, 30m, 90, new LeavePolicy());
            Check.True(r.Allowed, "90 days inside an empty cycle must be allowed");
            Check.Equal(1, r.Splits.Count, "one slab only");
            Check.Equal(1, r.Splits[0].SlabIndex, "slab 1");
            Check.Equal(100m, r.Splits[0].PayPct, "slab 1 pays 100 percent");
            Check.Equal(360, r.RemainingDays, "the full cycle is available before the request");
            Check.Equal(270, r.RemainingDaysAfter, "360 - 90 = 270 remaining after");
        }

        private static void TestSickSlabSplit()
        {
            // 80 days consumed; 10 left in slab 1 -> 10@100 + 10@75
            SickCycleResult r = SickCycleCalculator.Calculate(
                new DateTime(2020, 1, 1), new DateTime(2026, 7, 1), 80, 30m, 20, new LeavePolicy());
            Check.True(r.Allowed, "the request fits the cycle");
            Check.Equal(2, r.Splits.Count, "the request splits across two slabs");
            Check.Equal(10, r.Splits[0].Days, "10 days in slab 1");
            Check.Equal(100m, r.Splits[0].PayPct, "slab 1 rate");
            Check.Equal(10, r.Splits[1].Days, "10 days in slab 2");
            Check.Equal(75m, r.Splits[1].PayPct, "slab 2 rate");
        }

        private static void TestSickAgeRule()
        {
            SickCycleResult under = SickCycleCalculator.Calculate(
                new DateTime(2020, 1, 1), new DateTime(2026, 7, 1), 180, 45m, 10, new LeavePolicy());
            Check.Equal(50m, under.Splits[0].PayPct, "under 50 -> slab 3 pays 50 percent");
            SickCycleResult over = SickCycleCalculator.Calculate(
                new DateTime(2020, 1, 1), new DateTime(2026, 7, 1), 180, 52m, 10, new LeavePolicy());
            Check.Equal(75m, over.Splits[0].PayPct, "50 or older -> slab 3 pays 75 percent");
        }

        private static void TestSickCycleRenewal()
        {
            // cycle fully consumed -> rejected
            SickCycleResult full = SickCycleCalculator.Calculate(
                new DateTime(2020, 1, 1), new DateTime(2026, 7, 1), 360, 30m, 5, new LeavePolicy());
            Check.True(!full.Allowed, "an exhausted cycle must reject");
            Check.Equal(0, full.RemainingDays, "no days remain");
            // 3 years later the cycle renews from the FIRST WORK DATE, not the request;
            // prior consumption belongs to the OLD cycle - the new cycle starts at 0
            SickCycleResult renewed = SickCycleCalculator.Calculate(
                new DateTime(2020, 1, 1), new DateTime(2029, 1, 2), 0, 30m, 5, new LeavePolicy());
            Check.True(renewed.Allowed, "a new cycle started 3 years after the first work date");
            Check.Equal(new DateTime(2029, 1, 1), renewed.CycleStart, "cycle start = first work date + 3 years");
            Check.Equal(360, renewed.RemainingDays, "the new cycle starts full");
        }

        // ---- carry forward -------------------------------------------------

        private static void TestCarryForwardCap()
        {
            CarryForwardResult r = CarryForwardCalculator.Calculate(12m, true, 5m,
                new DateTime(2026, 9, 30), DayRounding.KeepFraction, new LeavePolicy());
            Check.Equal(5m, r.CarriedDays, "only the cap is carried");
            Check.Equal(7m, r.ExpiredDays, "the surplus above the cap expires");
            Check.Equal(new DateTime(2026, 9, 30), r.ExpiryDate, "the expiry date is kept");
        }

        private static void TestCarryForwardDisabled()
        {
            CarryForwardResult r = CarryForwardCalculator.Calculate(12m, false, 5m,
                DateTime.MinValue, DayRounding.KeepFraction, new LeavePolicy());
            Check.Equal(0m, r.CarriedDays, "nothing is carried when disabled");
            Check.Equal(12m, r.ExpiredDays, "the whole leftover expires");
        }

        // ---- permissions ---------------------------------------------------

        private static void TestPermissionBounds()
        {
            PermissionResult low = PermissionCalculator.Calculate(0.5m, 0, 0m, new LeavePolicy());
            Check.True(!low.Allowed, "below the 1h minimum must reject");
            PermissionResult high = PermissionCalculator.Calculate(2.5m, 0, 0m, new LeavePolicy());
            Check.True(!high.Allowed, "above the 2h maximum must reject");
            PermissionResult ok = PermissionCalculator.Calculate(1m, 0, 0m, new LeavePolicy());
            Check.True(ok.Allowed, "a 1h permission is valid");
            PermissionResult ok2 = PermissionCalculator.Calculate(2m, 0, 0m, new LeavePolicy());
            Check.True(ok2.Allowed, "a 2h permission is valid");
        }

        private static void TestPermissionMonthlyCap()
        {
            PermissionResult third = PermissionCalculator.Calculate(1m, 2, 3m, new LeavePolicy());
            Check.True(third.Allowed, "the third permission of the month is allowed");
            PermissionResult fourth = PermissionCalculator.Calculate(1m, 3, 4m, new LeavePolicy());
            Check.True(!fourth.Allowed, "a fourth permission must be rejected");
        }

        private static void TestPermissionModeA()
        {
            LeavePolicy policy = new LeavePolicy();
            policy.PermissionModeA = true;
            PermissionResult first = PermissionCalculator.Calculate(2m, 0, 0m, policy);
            Check.Equal(1m, first.DeductOrdinaryDays, "Mode A: the first permission deducts one day");
            PermissionResult second = PermissionCalculator.Calculate(2m, 1, 2m, policy);
            Check.Equal(0m, second.DeductOrdinaryDays, "Mode A: later permissions deduct nothing");
        }

        private static void TestPermissionModeB()
        {
            LeavePolicy policy = new LeavePolicy();
            policy.PermissionModeA = false;
            // pool 5h + 2h = 7h -> crosses one 6h boundary -> 1 day
            PermissionResult crossing = PermissionCalculator.Calculate(2m, 2, 5m, policy);
            Check.Equal(1m, crossing.DeductOrdinaryDays, "Mode B: crossing 6h deducts one day");
            Check.Equal(7m, crossing.PoolHoursAfter, "the pool accumulates to 7h");
            // pool 6h + 2h = 8h -> floor(8/6)=1 equals floor(6/6)=1 -> no NEW day
            PermissionResult inside = PermissionCalculator.Calculate(2m, 3, 6m, policy);
            Check.Equal(0m, inside.DeductOrdinaryDays, "Mode B: no new boundary crossed -> no deduction");
            // pool 10h + 2h = 12h -> floor(12/6)=2 - floor(10/6)=1 -> 1 new day
            PermissionResult again = PermissionCalculator.Calculate(2m, 1, 10m, policy);
            Check.Equal(1m, again.DeductOrdinaryDays, "Mode B: crossing 12h deducts the second day");
        }
    }
}
