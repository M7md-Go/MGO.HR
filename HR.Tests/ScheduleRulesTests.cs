using System;
using System.Collections.Generic;
using HR.BLL;
using HR.Entities;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for SC phase 5 (schedules): the schedule approval state
    /// machine, the stored status literals, the pure rotation-template
    /// parsing, the rotation application engine and the period bounds.
    /// Every test here exercises PURE helpers only - no database, no
    /// AppContext, identical results on Access and PostgreSQL.
    /// </summary>
    internal static class ScheduleRulesTests
    {
        public static void RunAll()
        {
            TestRunner.Run("SC1: schedule workflow - full state-transition matrix", TestScheduleStateTransitionMatrix);
            TestRunner.Run("SC2: schedule workflow - status constants stay the stored DB literals", TestScheduleStatusConstants);
            TestRunner.Run("SC3: rotation - template name parsing", TestRotationTemplateNamesParsing);
            TestRunner.Run("SC4: rotation - template spec parsing (valid/invalid/unknown)", TestRotationTemplateSpecParsing);
            TestRunner.Run("SC5: rotation - ApplyRotation cycling, DEF/REST, holiday fallback", TestApplyRotation);
            TestRunner.Run("SC8: rotation - pattern day counts are applied (ENT2 closes SC5b2)", TestApplyRotationCounts);
            TestRunner.Run("SC6: schedule - period bounds validation", TestValidatePeriodBounds);
            TestRunner.Run("SC7: shifts - the single effective-hours rule", TestEffectiveHoursRule);
        }

        /// <summary>The schedule approval matrix: Draft and Rejected may be
        /// submitted; only Submitted may be approved or rejected; Approved is
        /// terminal (nothing legal); hostile null/empty inputs behave like
        /// Draft, matching the historical normalization. Any lifecycle change
        /// must update this table consciously.</summary>
        private static void TestScheduleStateTransitionMatrix()
        {
            string[] statuses = new string[]
            {
                ScheduleBLL.StatusDraft,
                ScheduleBLL.StatusSubmitted,
                ScheduleBLL.StatusApproved,
                ScheduleBLL.StatusRejected,
                null,
                ""
            };
            foreach (string status in statuses)
            {
                bool decide = status == ScheduleBLL.StatusSubmitted;
                bool submit = !(status == ScheduleBLL.StatusSubmitted || status == ScheduleBLL.StatusApproved);
                Check.Equal(submit, ScheduleBLL.CanSubmit(status), "CanSubmit(" + status + ")");
                Check.Equal(decide, ScheduleBLL.CanApprove(status), "CanApprove(" + status + ")");
                Check.Equal(decide, ScheduleBLL.CanReject(status), "CanReject(" + status + ")");
            }
            // Approved is terminal: no decision, no re-submit, no rejection.
            Check.True(!ScheduleBLL.CanSubmit(ScheduleBLL.StatusApproved)
                    && !ScheduleBLL.CanApprove(ScheduleBLL.StatusApproved)
                    && !ScheduleBLL.CanReject(ScheduleBLL.StatusApproved),
                "Approved must be a terminal state");
        }

        /// <summary>The status constants are stored DB literals in
        /// MonthlySchedules.Status; renaming them would orphan every stored
        /// row, so they are pinned to the exact strings.</summary>
        private static void TestScheduleStatusConstants()
        {
            Check.Equal("Draft", ScheduleBLL.StatusDraft, "StatusDraft");
            Check.Equal("Submitted", ScheduleBLL.StatusSubmitted, "StatusSubmitted");
            Check.Equal("Approved", ScheduleBLL.StatusApproved, "StatusApproved");
            Check.Equal("Rejected", ScheduleBLL.StatusRejected, "StatusRejected");
            HashSet<string> distinct = new HashSet<string>();
            distinct.Add(ScheduleBLL.StatusDraft);
            distinct.Add(ScheduleBLL.StatusSubmitted);
            distinct.Add(ScheduleBLL.StatusApproved);
            distinct.Add(ScheduleBLL.StatusRejected);
            Check.Equal(4, distinct.Count, "status constants must stay distinct");
        }

        /// <summary>Pure parsing of the Sch.RotationTemplates raw value into
        /// template names: trimmed, '='-entries only, empty raw yields none.</summary>
        private static void TestRotationTemplateNamesParsing()
        {
            Check.Equal(0, ScheduleBLL.ParseRotationTemplateNames("").Count, "empty raw must give no names");
            List<string> names = ScheduleBLL.ParseRotationTemplateNames("Morning=DEF:5,REST:2;Night= N1:3,FR:1 ");
            Check.Equal(2, names.Count, "two templates expected");
            Check.Equal("Morning", names[0], "first name");
            Check.Equal("Night", names[1], "second name trimmed");
            names = ScheduleBLL.ParseRotationTemplateNames("Bad;Ok=DEF:1");
            Check.Equal(1, names.Count, "entries without '=' are skipped");
            Check.Equal("Ok", names[0], "the valid name survives");
        }

        /// <summary>Pure parsing of one template spec: valid round-trip, code
        /// uppercasing, invalid/zero counts and empty or unknown templates all
        /// throw BusinessException.</summary>
        private static void TestRotationTemplateSpecParsing()
        {
            List<KeyValuePair<string, int>> spec = ScheduleBLL.ParseRotationTemplateSpec("Two=DEF:5,REST:2", "Two");
            Check.Equal(2, spec.Count, "spec length");
            Check.Equal("DEF", spec[0].Key, "slot 1 code");
            Check.Equal(5, spec[0].Value, "slot 1 count");
            Check.Equal("REST", spec[1].Key, "slot 2 code");
            Check.Equal(2, spec[1].Value, "slot 2 count");

            spec = ScheduleBLL.ParseRotationTemplateSpec("Two=m1:3,fr:1", "Two");
            Check.Equal("M1", spec[0].Key, "codes are uppercased");
            Check.Equal("FR", spec[1].Key, "rest code uppercased");

            spec = ScheduleBLL.ParseRotationTemplateSpec("Two=BAD,DEF:4", "Two");
            Check.Equal(1, spec.Count, "entries without CODE:count are skipped");
            Check.Equal(4, spec[0].Value, "the valid entry survives");

            ThrowsBusinessException(delegate { ScheduleBLL.ParseRotationTemplateSpec("Two=DEF:x", "Two"); }, "non-numeric count");
            ThrowsBusinessException(delegate { ScheduleBLL.ParseRotationTemplateSpec("Two=DEF:0", "Two"); }, "zero count");
            ThrowsBusinessException(delegate { ScheduleBLL.ParseRotationTemplateSpec("Two=DEF:-1", "Two"); }, "negative count");
            ThrowsBusinessException(delegate { ScheduleBLL.ParseRotationTemplateSpec("Two=", "Two"); }, "empty pattern");
            ThrowsBusinessException(delegate { ScheduleBLL.ParseRotationTemplateSpec("Two=DEF:5", "Nope"); }, "unknown template name");
        }

        /// <summary>ApplyRotation builds one employee's full month by cycling
        /// the pattern from day 1: DEF/REST resolve directly, named codes
        /// resolve through the shift dictionary, work slots on public holidays
        /// fall back to the rest shift, and invalid inputs throw. Since ENT2
        /// (owner-approved) each pattern entry repeats for its parsed day
        /// count, closing the SC5b2 gap where the count was parsed but
        /// ignored - previously one day per entry.</summary>
        private static void TestApplyRotation()
        {
            Dictionary<int, Shift> shifts = new Dictionary<int, Shift>();
            Shift work = new Shift();
            work.ShiftId = 10;
            work.ShiftCode = "M1";
            work.CategoryCode = "Work";
            work.StartTime = "08:00";
            work.DurationHrs = 8f;
            Shift rest = new Shift();
            rest.ShiftId = 20;
            rest.ShiftCode = "FR";
            rest.CategoryCode = "Rest";
            shifts[10] = work;
            shifts[20] = rest;

            // cycling: DEF:2,REST:1 over December (31 days).
            // ENT2 decision (owner-approved): the parsed count IS applied -
            // DEF:2,REST:1 expands to [DEF,DEF,REST], a 3-day cycle of two
            // work days then one rest day (previously one day per entry,
            // SC5b2). December: 31 mod 3 = 1 so day 31 restarts the cycle.
            List<KeyValuePair<string, int>> pattern = new List<KeyValuePair<string, int>>();
            pattern.Add(new KeyValuePair<string, int>("DEF", 2));
            pattern.Add(new KeyValuePair<string, int>("REST", 1));
            Dictionary<int, Dictionary<int, int>> cells = ScheduleBLL.ApplyRotation(2026, 12, pattern, shifts, 10, 20, null);
            Dictionary<int, int> row = cells[1];
            Check.Equal(31, row.Count, "one employee row with every day of December");
            Check.Equal(10, row[1], "day 1 work - count 2 applied");
            Check.Equal(10, row[2], "day 2 work - second day of the DEF pair");
            Check.Equal(20, row[3], "day 3 rest");
            Check.Equal(10, row[4], "day 4 work - cycle restarts");
            Check.Equal(10, row[5], "day 5 work");
            Check.Equal(20, row[6], "day 6 rest");
            Check.Equal(10, row[31], "day 31 work - cycle position 1");

            // explicit shift codes resolve case-insensitively by ShiftCode
            pattern = new List<KeyValuePair<string, int>>();
            pattern.Add(new KeyValuePair<string, int>("m1", 1));
            pattern.Add(new KeyValuePair<string, int>("FR", 1));
            cells = ScheduleBLL.ApplyRotation(2026, 1, pattern, shifts, 10, 20, null);
            row = cells[1];
            Check.Equal(10, row[1], "named work code");
            Check.Equal(20, row[2], "named rest code");

            // holiday fallback: a work slot on a public holiday becomes rest
            HashSet<int> holidays = new HashSet<int>();
            holidays.Add(3);
            pattern = new List<KeyValuePair<string, int>>();
            pattern.Add(new KeyValuePair<string, int>("DEF", 1));
            cells = ScheduleBLL.ApplyRotation(2026, 1, pattern, shifts, 10, 20, holidays);
            row = cells[1];
            Check.Equal(10, row[2], "day 2 normal work");
            Check.Equal(20, row[3], "holiday work falls back to rest");
            Check.Equal(10, row[4], "day 4 back to work");
            Check.Equal(10, row[1], "non-holiday days stay work");

            // a rest slot on a holiday stays rest (no forced change)
            pattern = new List<KeyValuePair<string, int>>();
            pattern.Add(new KeyValuePair<string, int>("REST", 1));
            cells = ScheduleBLL.ApplyRotation(2026, 1, pattern, shifts, 10, 20, holidays);
            row = cells[1];
            Check.Equal(20, row[1], "holiday rest slot stays rest");

            // invalid inputs throw BusinessException
            ThrowsBusinessException(delegate { ScheduleBLL.ApplyRotation(2026, 1, null, shifts, 10, 20, null); }, "null pattern");
            pattern = new List<KeyValuePair<string, int>>();
            ThrowsBusinessException(delegate { ScheduleBLL.ApplyRotation(2026, 1, pattern, shifts, 10, 20, null); }, "empty pattern");
            pattern.Add(new KeyValuePair<string, int>("ZZ", 1));
            ThrowsBusinessException(delegate { ScheduleBLL.ApplyRotation(2026, 1, pattern, shifts, 10, 20, null); }, "unknown shift code");
            pattern[0] = new KeyValuePair<string, int>("DEF", 1);
            ThrowsBusinessException(delegate { ScheduleBLL.ApplyRotation(2026, 1, pattern, shifts, null, 20, null); }, "missing default shift");
            ThrowsBusinessException(delegate { ScheduleBLL.ApplyRotation(2026, 1, pattern, shifts, 10, null, null); }, "missing rest shift");
        }

        /// <summary>SC8 (ENT2 - closes SC5b2): the parsed day count of each
        /// pattern entry is actually applied by ApplyRotation. DEF:5,FR:2
        /// yields a 7-day cycle of five work days then two rest days, and the
        /// holiday fallback only replaces WORK slots while REST-pattern days
        /// keep their rest shift on a holiday.</summary>
        private static void TestApplyRotationCounts()
        {
            Dictionary<int, Shift> shifts = new Dictionary<int, Shift>();
            Shift work = new Shift();
            work.ShiftId = 10;
            work.ShiftCode = "M1";
            work.CategoryCode = "Work";
            work.StartTime = "08:00";
            work.DurationHrs = 8f;
            Shift rest = new Shift();
            rest.ShiftId = 20;
            rest.ShiftCode = "FR";
            rest.CategoryCode = "Rest";
            shifts[10] = work;
            shifts[20] = rest;

            // DEF:5,FR:2 over January 2026 (31 days, cycle length 7):
            // days 1-5 work, 6-7 rest, 8-12 work, 13-14 rest, ..., 27-28 rest,
            // 29-31 work (cycle restarts after the 4 full cycles).
            List<KeyValuePair<string, int>> pattern = new List<KeyValuePair<string, int>>();
            pattern.Add(new KeyValuePair<string, int>("DEF", 5));
            pattern.Add(new KeyValuePair<string, int>("FR", 2));
            Dictionary<int, Dictionary<int, int>> cells = ScheduleBLL.ApplyRotation(2026, 1, pattern, shifts, 10, 20, null);
            Dictionary<int, int> row = cells[1];
            Check.Equal(31, row.Count, "January fully covered");
            Check.Equal(10, row[5], "day 5 - last day of the DEF run of five");
            Check.Equal(20, row[6], "day 6 - first FR rest day");
            Check.Equal(20, row[7], "day 7 - second FR rest day");
            Check.Equal(10, row[12], "day 12 - last day of the second DEF run");
            Check.Equal(20, row[13], "day 13 - second cycle rest");
            Check.Equal(20, row[14], "day 14 - second cycle rest");
            Check.Equal(20, row[28], "day 28 - fourth cycle rest");
            Check.Equal(10, row[29], "day 29 - fifth cycle restarts with work");
            Check.Equal(10, row[31], "day 31 - cycle position 3");

            // count + holiday interaction: DEF:2,REST:1 with holidays on days
            // 1 and 3. Day 3 is a REST-pattern day so it stays rest; day 1 is
            // a WORK-pattern day on a holiday so it falls back to rest.
            HashSet<int> holidays = new HashSet<int>();
            holidays.Add(1);
            holidays.Add(3);
            pattern = new List<KeyValuePair<string, int>>();
            pattern.Add(new KeyValuePair<string, int>("DEF", 2));
            pattern.Add(new KeyValuePair<string, int>("REST", 1));
            cells = ScheduleBLL.ApplyRotation(2026, 1, pattern, shifts, 10, 20, holidays);
            row = cells[1];
            Check.Equal(20, row[1], "holiday on a WORK-pattern day falls back to rest");
            Check.Equal(10, row[2], "day 2 work - the DEF run continues");
            Check.Equal(20, row[3], "holiday on a REST-pattern day stays rest");
            Check.Equal(10, row[4], "day 4 work - cycle continues");
        }

        /// <summary>ValidatePeriod accepts years 2000-2100 and months 1-12
        /// (inclusive) and rejects everything outside those bounds.</summary>
        private static void TestValidatePeriodBounds()
        {
            ScheduleBLL.ValidatePeriod(2000, 1);   // exact lower bounds, no throw
            ScheduleBLL.ValidatePeriod(2026, 12);  // a current period, no throw
            ScheduleBLL.ValidatePeriod(2100, 12);  // exact upper bounds, no throw
            int[] badYears = new int[] { 1999, 2101, 0, -1 };
            foreach (int year in badYears)
            {
                ThrowsBusinessException(delegate { ScheduleBLL.ValidatePeriod(year, 6); }, "year " + year);
            }
            int[] badMonths = new int[] { 0, 13, -3 };
            foreach (int month in badMonths)
            {
                ThrowsBusinessException(delegate { ScheduleBLL.ValidatePeriod(2026, month); }, "month " + month);
            }
        }

        /// <summary>The effective-hours rule is now single-sourced in
        /// ShiftBLL (phase 6 UI6a - it used to be duplicated five times);
        /// this pins its precedence chain and the non-positive clamp so the
        /// UI totals always match the schedule-change balance engine.</summary>
        private static void TestEffectiveHoursRule()
        {
            Shift shift = new Shift();
            shift.ShiftId = 1;
            shift.ShiftCode = "T1";
            shift.DurationHrs = 7.5f;
            shift.NormalHours = 8f;
            Check.Equal(7.5, ShiftBLL.EffectiveHours(shift), "DurationHrs wins over NormalHours");
            shift.DurationHrs = null;
            Check.Equal(8.0, ShiftBLL.EffectiveHours(shift), "NormalHours fallback");
            shift.NormalHours = null;
            Check.Equal(8.0, ShiftBLL.EffectiveHours(shift), "8h last default");
            shift.DurationHrs = -3f;
            Check.Equal(0.0, ShiftBLL.EffectiveHours(shift), "negative DurationHrs clamps to zero");
            shift.DurationHrs = 0f;
            Check.Equal(0.0, ShiftBLL.EffectiveHours(shift), "zero DurationHrs clamps to zero");
            shift.DurationHrs = null;
            shift.NormalHours = -1f;
            Check.Equal(0.0, ShiftBLL.EffectiveHours(shift), "negative NormalHours clamps to zero");
        }

        private static void ThrowsBusinessException(Action action, string label)
        {
            try
            {
                action();
            }
            catch (BusinessException)
            {
                return; // expected
            }
            throw new TestFailureException("expected BusinessException for " + label);
        }
    }
}
