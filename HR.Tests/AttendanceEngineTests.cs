using System;
using System.Collections.Generic;
using HR.Entities;
using HR.Services;

namespace HR.Tests
{
    /// <summary>
    /// Engine scenarios 1-12 of Docs/TEST_SCENARIOS.md plus the 2.0 regressions:
    /// P0 multi-month full-date keying, E-02 rest-day cross-midnight, SkipKeys
    /// manual-row protection, duplicate collapse and determinism. Test shifts:
    /// M = 07:00-13:00 (no cross day), L = 22:00-06:00 (CrossDay), FR = rest.
    /// Rules: grace 30/15, duplicate window 1 min, OT threshold 30 min,
    /// OT rate 1.5, holiday/rest rate 2.0, rest days = Friday,
    /// RestCrossMidnightHours = 4.
    /// </summary>
    internal static class AttendanceEngineTests
    {
        internal static void RunAll()
        {
            TestRunner.Run("S01 normal in/out => Present 360min, no exceptions", S01PresentOnTime);
            TestRunner.Run("S02 late 10min within grace => Present", S02LateWithinGrace);
            TestRunner.Run("S03 late 31min => Late + exception value 31", S03Late31);
            TestRunner.Run("S04 early leave 30min => EarlyLeave / 10min => Present", S04EarlyLeave);
            TestRunner.Run("S05 night shift cross-day exit lands on shift day", S05NightShiftCrossDay);
            TestRunner.Run("S06 in without out => MissingPunch", S06MissingOutPunch);
            TestRunner.Run("S07 exit-only punch => Absent (orphan not an arrival)", S07ExitWithoutArrival);
            TestRunner.Run("S07b no punches at all => Absent", S07bNoPunches);
            TestRunner.Run("S08 duplicate taps => Present + one ExtraPunch", S08DuplicatePunches);
            TestRunner.Run("S09 approved leave => Leave row", S09Leave);
            TestRunner.Run("S10 exempt mission beats leave; mission without shift", S10Mission);
            TestRunner.Run("S11 fixed/recurring holiday; holiday work => holiday OT", S11Holiday);
            TestRunner.Run("S12 weekly rest; rest work => OT; FR shift => WeeklyRest", S12WeeklyRest);
            TestRunner.Run("S13 P0 multi-month: full-date cell keying (Jul 15 vs Aug 15)", S13MultiMonth);
            TestRunner.Run("S14 E-02 rest-day continuation to 01:30 next day", S14E02Continuation);
            TestRunner.Run("S15 E-02 disabled (0) => legacy midnight cutoff", S15E02Disabled);
            TestRunner.Run("S16 E-02 guard: next day without work shift => no extension", S16E02Guard);
            TestRunner.Run("S17 SkipKeys protects manually edited day", S17SkipKeys);
            TestRunner.Run("S18 determinism: identical input => identical output", S18Determinism);
            TestRunner.Run("S19 punches of unknown/unmapped employees ignored", S19UnknownEmployee);
            TestRunner.Run("S20 schedule referencing missing shift; BadShift exception", S20BadShift);
            TestRunner.Run("S21 employee without shift => no Absent, rest rows only", S21NoShiftEmployee);
            TestRunner.Run("S22 workday overtime beyond threshold", S22WorkdayOvertime);
            TestRunner.Run("S23 late beyond 60-min incident cap => LateSettlement", S23LateSettlement);
            TestRunner.Run("S24 monthly late allowance cap crossed once", S24MonthlyLateAllowance);
            TestRunner.Run("S25 missing out punch with late => both exceptions", S25MissingPunchWithLate);
            TestRunner.Run("S26 punches on approved-leave day => LeaveWithPunch", S26LeaveWithPunch);
            TestRunner.Run("S27 late + early leave on the same day", S27LateAndEarlyLeaveTogether);
        }

        private static void S01PresentOnTime()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(13), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.True(row != null, "row for Monday exists");
            Check.Equal("Present", row.Status, "status");
            Check.Equal(1, row.ShiftId, "shift id");
            Check.Equal(360, row.MinutesWorked, "minutes worked");
            Check.Equal(0, row.OvertimeMin, "overtime");
            Check.Equal(0, row.LateMinutes, "late");
            Check.Equal(0, row.EarlyLeaveMinutes, "early");
            Check.Equal(EngineFixtures.Monday.AddHours(7), row.StartTime, "start time");
            Check.Equal(EngineFixtures.Monday.AddHours(13), row.EndTime, "end time");
            Check.True(row.IsManuallyChg == false, "engine rows are not manual");
            Check.Equal(0, output.Exceptions.Count, "exceptions");
            Check.Equal(0, output.OvertimeRows.Count, "overtime rows");
        }

        private static void S02LateWithinGrace()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7).AddMinutes(10), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(13), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("Present", row.Status, "status");
            Check.Equal(0, row.LateMinutes, "late");
            Check.Equal(350, row.MinutesWorked, "minutes worked");
            Check.Equal(0, output.Exceptions.Count, "exceptions");
        }

        private static void S03Late31()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7).AddMinutes(31), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(13), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("Late", row.Status, "status");
            Check.Equal(31, row.LateMinutes, "late minutes from shift start");
            Check.Equal(329, row.MinutesWorked, "minutes worked");
            Check.Equal(1, output.Exceptions.Count, "exceptions");
            AttendanceException exc = EngineFixtures.ExceptionOf(output, "Late");
            Check.True(exc != null, "Late exception exists");
            Check.Equal(31, exc.ExcValue, "exception value");
        }

        private static void S04EarlyLeave()
        {
            EngineCalculationInput early = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(early, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(early, EngineFixtures.Monday.AddHours(7), 0);
            EngineFixtures.AddPunch(early, EngineFixtures.Monday.AddHours(12).AddMinutes(30), 1);

            EngineCalculationOutput earlyOut = AttendanceEngine.Calculate(early);

            Attendance row = EngineFixtures.RowFor(earlyOut, EngineFixtures.Monday);
            Check.Equal("EarlyLeave", row.Status, "status 12:30");
            Check.Equal(30, row.EarlyLeaveMinutes, "early leave minutes");
            Check.Equal(330, row.MinutesWorked, "minutes worked");
            Check.Equal(1, earlyOut.Exceptions.Count, "exceptions 12:30");
            Check.True(EngineFixtures.ExceptionOf(earlyOut, "EarlyLeave") != null, "EarlyLeave exception");
            Check.True(EngineFixtures.ExceptionOf(earlyOut, "EarlyLeave").ExcValue == 30, "early exception value");

            EngineCalculationInput within = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(within, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(within, EngineFixtures.Monday.AddHours(7), 0);
            EngineFixtures.AddPunch(within, EngineFixtures.Monday.AddHours(12).AddMinutes(50), 1);

            EngineCalculationOutput withinOut = AttendanceEngine.Calculate(within);

            Attendance row2 = EngineFixtures.RowFor(withinOut, EngineFixtures.Monday);
            Check.Equal("Present", row2.Status, "status 12:50");
            Check.Equal(0, row2.EarlyLeaveMinutes, "early leave within grace");
            Check.Equal(350, row2.MinutesWorked, "minutes worked");
            Check.Equal(0, withinOut.Exceptions.Count, "exceptions 12:50");
        }

        private static void S05NightShiftCrossDay()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Tuesday, EngineFixtures.Wednesday);
            EngineFixtures.AddCell(input, EngineFixtures.Tuesday, 2);
            EngineFixtures.AddPunch(input, EngineFixtures.Tuesday.AddHours(22), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Wednesday.AddHours(6), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "only the shift day gets a row (no phantom Wednesday Absent)");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Tuesday);
            Check.True(row != null, "row for Tuesday exists");
            Check.Equal("Present", row.Status, "status");
            Check.Equal(2, row.ShiftId, "night shift id");
            Check.Equal(480, row.MinutesWorked, "minutes worked 8h");
            Check.Equal(0, row.LateMinutes, "late");
            Check.Equal(0, row.EarlyLeaveMinutes, "early");
            Check.Equal(EngineFixtures.Tuesday.AddHours(22), row.StartTime, "start time on shift day");
            Check.Equal(EngineFixtures.Wednesday.AddHours(6), row.EndTime, "exit assigned to the shift it closes");
            Check.Equal(0, output.Exceptions.Count, "exceptions");
        }

        private static void S06MissingOutPunch()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7), 0);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("MissingPunch", row.Status, "status");
            Check.Equal(EngineFixtures.Monday.AddHours(7), row.StartTime, "start time kept");
            Check.True(row.EndTime == null, "no end time");
            Check.True(row.MinutesWorked == null, "no worked minutes");
            Check.Equal(0, row.LateMinutes, "late 0 for on-time arrival");
            Check.Equal(0, row.EarlyLeaveMinutes, "early 0");
            Check.Equal(1, output.Exceptions.Count, "exceptions");
            Check.True(EngineFixtures.ExceptionOf(output, "MissingPunch") != null, "MissingPunch exception");
        }

        private static void S07ExitWithoutArrival()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(14), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("Absent", row.Status, "status");
            Check.Equal(1, row.ShiftId, "shift id");
            Check.True(row.StartTime == null && row.EndTime == null, "no paired times");
            Check.Equal(1, output.Exceptions.Count, "exceptions");
            Check.True(EngineFixtures.ExceptionOf(output, "Absent") != null, "Absent exception");
        }

        private static void S07bNoPunches()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Check.Equal("Absent", EngineFixtures.RowFor(output, EngineFixtures.Monday).Status, "status");
            Check.Equal(1, EngineFixtures.ExceptionCount(output, "Absent"), "Absent exceptions");
        }

        private static void S08DuplicatePunches()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7).AddSeconds(30), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(13), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("Present", row.Status, "status");
            Check.Equal(EngineFixtures.Monday.AddHours(7), row.StartTime, "first in");
            Check.Equal(360, row.MinutesWorked, "worked from first in to last out");
            Check.Equal(1, output.Exceptions.Count, "exactly one exception");
            AttendanceException exc = EngineFixtures.ExceptionOf(output, "ExtraPunch");
            Check.True(exc != null, "ExtraPunch exception");
            Check.Equal(0, EngineFixtures.ExceptionCount(output, "Late"), "no Late");
            Check.Equal(0, EngineFixtures.ExceptionCount(output, "EarlyLeave"), "no EarlyLeave");
        }

        private static void S09Leave()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            LeaveRequest leave = new LeaveRequest();
            leave.EmployeeId = 1;
            leave.StartDate = EngineFixtures.Monday;
            leave.EndDate = EngineFixtures.Monday;
            input.ApprovedLeaves.Add(leave);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("Leave", row.Status, "status");
            Check.Equal(1, row.ShiftId, "shift id kept");
            Check.True(row.StartTime == null && row.EndTime == null, "no punch times");
            Check.Equal(0, output.Exceptions.Count, "exceptions");
        }

        private static void S10Mission()
        {
            EngineCalculationInput both = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(both, EngineFixtures.Monday, 1);
            Mission mission = new Mission();
            mission.EmployeeId = 1;
            mission.StartDate = EngineFixtures.Monday;
            mission.EndDate = EngineFixtures.Monday;
            mission.IsExemptAtt = true;
            both.ApprovedMissions.Add(mission);
            LeaveRequest leave = new LeaveRequest();
            leave.EmployeeId = 1;
            leave.StartDate = EngineFixtures.Monday;
            leave.EndDate = EngineFixtures.Monday;
            both.ApprovedLeaves.Add(leave);

            EngineCalculationOutput output = AttendanceEngine.Calculate(both);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Check.Equal("Mission", EngineFixtures.RowFor(output, EngineFixtures.Monday).Status, "exempt mission beats leave");

            EngineCalculationInput noShift = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Tuesday);
            Mission freeMission = new Mission();
            freeMission.EmployeeId = 1;
            freeMission.StartDate = EngineFixtures.Tuesday;
            freeMission.EndDate = EngineFixtures.Tuesday;
            freeMission.IsExemptAtt = true;
            noShift.ApprovedMissions.Add(freeMission);

            EngineCalculationOutput output2 = AttendanceEngine.Calculate(noShift);

            Check.Equal(1, output2.AttendanceRows.Count, "Tuesday mission row (Monday non-rest without shift => nothing)");
            Attendance row2 = EngineFixtures.RowFor(output2, EngineFixtures.Tuesday);
            Check.Equal("Mission", row2.Status, "status");
            Check.True(row2.ShiftId == null, "no shift id without schedule cell");
        }

        private static void S11Holiday()
        {
            EngineCalculationInput fixed_ = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(fixed_, EngineFixtures.Monday, 1);
            fixed_.Holidays.Add(Holiday(EngineFixtures.Monday, false));

            EngineCalculationOutput out1 = AttendanceEngine.Calculate(fixed_);

            Check.Equal(1, out1.AttendanceRows.Count, "attendance rows");
            Attendance row1 = EngineFixtures.RowFor(out1, EngineFixtures.Monday);
            Check.Equal("Holiday", row1.Status, "fixed holiday status");
            Check.Equal(1, row1.ShiftId, "shift id");
            Check.Equal(0, out1.OvertimeRows.Count, "no OT without punches");

            EngineCalculationInput recurring = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(recurring, EngineFixtures.Monday, 1);
            recurring.Holidays.Add(Holiday(new DateTime(2000, 7, 1), true));

            EngineCalculationOutput out2 = AttendanceEngine.Calculate(recurring);

            Check.Equal("Holiday", EngineFixtures.RowFor(out2, EngineFixtures.Monday).Status, "recurring month-day holiday");

            EngineCalculationInput worked = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(worked, EngineFixtures.Monday, 1);
            worked.Holidays.Add(Holiday(EngineFixtures.Monday, false));
            EngineFixtures.AddPunch(worked, EngineFixtures.Monday.AddHours(8), 0);
            EngineFixtures.AddPunch(worked, EngineFixtures.Monday.AddHours(16), 1);

            EngineCalculationOutput out3 = AttendanceEngine.Calculate(worked);

            Attendance row3 = EngineFixtures.RowFor(out3, EngineFixtures.Monday);
            Check.Equal("Holiday", row3.Status, "status with punches");
            Check.Equal(480, row3.MinutesWorked, "worked minutes");
            Check.Equal(480, row3.OvertimeMin, "all rest-day work counted as OT");
            Check.Equal(1, out3.OvertimeRows.Count, "one auto OT row");
            Overtime ot = out3.OvertimeRows[0];
            Check.Equal(480, ot.ActualMinutes, "OT minutes");
            Check.Equal(2.0, ot.Rate, "holiday OT rate");
            Check.Equal("Auto", ot.Source, "source");
            Check.Equal("Pending", ot.Status, "pending until approved");
        }

        private static void S12WeeklyRest()
        {
            EngineCalculationInput idle = EngineFixtures.Input(EngineFixtures.Friday, EngineFixtures.Friday);

            EngineCalculationOutput out1 = AttendanceEngine.Calculate(idle);

            Check.Equal(1, out1.AttendanceRows.Count, "attendance rows");
            Attendance row1 = EngineFixtures.RowFor(out1, EngineFixtures.Friday);
            Check.Equal("WeeklyRest", row1.Status, "rest status");
            Check.True(row1.ShiftId == null, "no shift id");
            Check.Equal(0, out1.Exceptions.Count, "no deductions on rest day");

            EngineCalculationInput worked = EngineFixtures.Input(EngineFixtures.Friday, EngineFixtures.Friday);
            EngineFixtures.AddPunch(worked, EngineFixtures.Friday.AddHours(9), 0);
            EngineFixtures.AddPunch(worked, EngineFixtures.Friday.AddHours(17), 1);

            EngineCalculationOutput out2 = AttendanceEngine.Calculate(worked);

            Attendance row2 = EngineFixtures.RowFor(out2, EngineFixtures.Friday);
            Check.Equal("WeeklyRest", row2.Status, "status with punches");
            Check.Equal(480, row2.MinutesWorked, "worked minutes");
            Check.Equal(480, row2.OvertimeMin, "rest OT minutes");
            Check.Equal(1, out2.OvertimeRows.Count, "one OT row");
            Check.Equal(2.0, out2.OvertimeRows[0].Rate, "holiday OT rate");

            EngineCalculationInput restShiftDay = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(restShiftDay, EngineFixtures.Monday, 3);

            EngineCalculationOutput out3 = AttendanceEngine.Calculate(restShiftDay);

            Attendance row3 = EngineFixtures.RowFor(out3, EngineFixtures.Monday);
            Check.Equal("WeeklyRest", row3.Status, "FR shift without punches");
            Check.Equal(3, row3.ShiftId, "rest shift id");
        }

        private static void S13MultiMonth()
        {
            DateTime july15 = new DateTime(2024, 7, 15);
            DateTime august15 = new DateTime(2024, 8, 15);
            DateTime august16 = new DateTime(2024, 8, 16);
            EngineCalculationInput input = EngineFixtures.Input(new DateTime(2024, 7, 14), august16);
            EngineFixtures.AddCell(input, july15, 1);
            EngineFixtures.AddCell(input, august15, 2);
            EngineFixtures.AddPunch(input, july15.AddHours(7), 0);
            EngineFixtures.AddPunch(input, july15.AddHours(13), 1);
            EngineFixtures.AddPunch(input, august15.AddHours(22), 0);
            EngineFixtures.AddPunch(input, august16.AddHours(6), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            int scheduledRows = 0;
            Attendance julyRow = null;
            Attendance augustRow = null;
            foreach (Attendance row in output.AttendanceRows)
            {
                if (row.ShiftId != null)
                {
                    scheduledRows++;
                    if (row.AttDate == july15) { julyRow = row; }
                    if (row.AttDate == august15) { augustRow = row; }
                }
            }
            Check.Equal(2, scheduledRows, "each month keeps its own shift");
            Check.True(julyRow != null, "July 15 row exists");
            Check.Equal(1, julyRow.ShiftId, "July 15 keeps shift M (not overwritten by August day-number)");
            Check.Equal("Present", julyRow.Status, "July status");
            Check.Equal(360, julyRow.MinutesWorked, "July worked minutes");
            Check.True(augustRow != null, "August 15 row exists");
            Check.Equal(2, augustRow.ShiftId, "August 15 gets shift L");
            Check.Equal("Present", augustRow.Status, "August status");
            Check.Equal(480, augustRow.MinutesWorked, "August night worked minutes");
            Check.Equal(august16.AddHours(6), augustRow.EndTime, "cross-day exit assigned to August shift");
        }

        private static void S14E02Continuation()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Friday, EngineFixtures.Saturday);
            EngineFixtures.AddCell(input, EngineFixtures.Saturday, 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Friday.AddHours(20), null);
            EngineFixtures.AddPunch(input, EngineFixtures.Friday.AddHours(23), null);
            EngineFixtures.AddPunch(input, EngineFixtures.Saturday.AddHours(1).AddMinutes(30), 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Saturday.AddHours(6).AddMinutes(55), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Saturday.AddHours(13), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Attendance restRow = EngineFixtures.RowFor(output, EngineFixtures.Friday);
            Check.True(restRow != null, "Friday rest row exists");
            Check.Equal("WeeklyRest", restRow.Status, "Friday status");
            Check.Equal(330, restRow.MinutesWorked, "span extended to 01:30 (20:00 + 5.5h)");
            Check.Equal(330, restRow.OvertimeMin, "rest OT minutes");

            Attendance workRow = EngineFixtures.RowFor(output, EngineFixtures.Saturday);
            Check.True(workRow != null, "Saturday work row exists");
            Check.Equal("Present", workRow.Status, "Saturday status");
            Check.Equal(EngineFixtures.Saturday.AddHours(6).AddMinutes(55), workRow.StartTime, "flagged IN stays with Saturday");
            Check.Equal(EngineFixtures.Saturday.AddHours(13), workRow.EndTime, "Saturday exit");
            Check.Equal(365, workRow.MinutesWorked, "Saturday worked minutes");

            Check.Equal(1, output.OvertimeRows.Count, "one OT row (rest day)");
            Check.Equal(330, output.OvertimeRows[0].ActualMinutes, "rest OT minutes");
            Check.Equal(2.0, output.OvertimeRows[0].Rate, "holiday OT rate");
            Check.Equal(0, output.Exceptions.Count, "no exceptions");
        }

        private static void S15E02Disabled()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Friday, EngineFixtures.Saturday);
            EngineFixtures.AddCell(input, EngineFixtures.Saturday, 1);
            input.Rules.RestCrossMidnightHours = 0;
            EngineFixtures.AddPunch(input, EngineFixtures.Friday.AddHours(20), null);
            EngineFixtures.AddPunch(input, EngineFixtures.Friday.AddHours(23), null);
            EngineFixtures.AddPunch(input, EngineFixtures.Saturday.AddHours(1).AddMinutes(30), null);
            EngineFixtures.AddPunch(input, EngineFixtures.Saturday.AddHours(6).AddMinutes(55), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Saturday.AddHours(13), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Attendance restRow = EngineFixtures.RowFor(output, EngineFixtures.Friday);
            Check.Equal(180, restRow.MinutesWorked, "legacy span ends at midnight (20:00-23:00)");
            Check.Equal(180, restRow.OvertimeMin, "legacy OT minutes");

            Attendance workRow = EngineFixtures.RowFor(output, EngineFixtures.Saturday);
            Check.Equal("Present", workRow.Status, "Saturday still pairs from its own window");
            Check.Equal(365, workRow.MinutesWorked, "Saturday worked minutes");
        }

        private static void S16E02Guard()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Friday, EngineFixtures.Saturday);
            EngineFixtures.AddPunch(input, EngineFixtures.Friday.AddHours(20), null);
            EngineFixtures.AddPunch(input, EngineFixtures.Friday.AddHours(23), null);
            EngineFixtures.AddPunch(input, EngineFixtures.Saturday.AddHours(1).AddMinutes(30), null);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "only the rest day gets a row (Saturday no shift => nothing)");
            Attendance restRow = EngineFixtures.RowFor(output, EngineFixtures.Friday);
            Check.Equal(180, restRow.MinutesWorked, "no extension when next day has no work shift");
            Check.Equal(180, restRow.OvertimeMin, "rest OT minutes");
            Check.Equal(1, output.OvertimeRows.Count, "one OT row");
            Check.Equal(0, output.Exceptions.Count, "no exceptions");
        }

        private static void S17SkipKeys()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(13), 1);
            input.SkipKeys.Add("1|" + EngineFixtures.Monday.Ticks);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(0, output.AttendanceRows.Count, "manually edited day not touched");
            Check.Equal(0, output.Exceptions.Count, "no exceptions for skipped day");
            Check.Equal(0, output.OvertimeRows.Count, "no OT rows");
        }

        private static void S18Determinism()
        {
            EngineCalculationOutput first = AttendanceEngine.Calculate(BuiltInput());
            EngineCalculationOutput second = AttendanceEngine.Calculate(BuiltInput());

            Check.Equal(first.AttendanceRows.Count, second.AttendanceRows.Count, "same attendance count on re-run");
            Check.Equal(first.Exceptions.Count, second.Exceptions.Count, "same exception count on re-run");
            Check.Equal(first.OvertimeRows.Count, second.OvertimeRows.Count, "same OT count on re-run");
            for (int i = 0; i < first.AttendanceRows.Count; i++)
            {
                Check.Equal(first.AttendanceRows[i].AttDate, second.AttendanceRows[i].AttDate, "row " + i + " date");
                Check.Equal(first.AttendanceRows[i].Status, second.AttendanceRows[i].Status, "row " + i + " status");
                Check.Equal(first.AttendanceRows[i].MinutesWorked, second.AttendanceRows[i].MinutesWorked, "row " + i + " minutes");
            }
        }

        private static EngineCalculationInput BuiltInput()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Wednesday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddCell(input, EngineFixtures.Tuesday, 2);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7).AddMinutes(31), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(13), 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Tuesday.AddHours(22), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Wednesday.AddHours(6), 1);
            return input;
        }

        private static void S19UnknownEmployee()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            input.Punches.Add(EngineFixtures.Punch(99, EngineFixtures.Monday.AddHours(7), 0));
            input.Punches.Add(EngineFixtures.Punch(99, EngineFixtures.Monday.AddHours(13), 1));
            input.Punches.Add(EngineFixtures.Punch(null, EngineFixtures.Monday.AddHours(8), 0));

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "scheduled day still evaluated");
            Check.Equal("Absent", EngineFixtures.RowFor(output, EngineFixtures.Monday).Status, "unmapped punches cannot fabricate attendance");
            Check.Equal(1, EngineFixtures.ExceptionCount(output, "Absent"), "Absent exception");
        }

        private static void S20BadShift()
        {
            EngineCalculationInput missing = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(missing, EngineFixtures.Monday, 99);

            EngineCalculationOutput out1 = AttendanceEngine.Calculate(missing);

            Check.Equal(0, out1.AttendanceRows.Count, "schedule cell pointing to a deleted shift is skipped safely");

            EngineCalculationInput broken = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(broken, EngineFixtures.Monday, 4);
            Shift badShift = new Shift();
            badShift.ShiftId = 4;
            badShift.ShiftCode = "X";
            badShift.StartTime = null;
            badShift.EndTime = "";
            broken.ShiftIndex[4] = badShift;

            EngineCalculationOutput out2 = AttendanceEngine.Calculate(broken);

            Check.Equal(0, out2.AttendanceRows.Count, "no attendance row for broken shift");
            Check.Equal(1, EngineFixtures.ExceptionCount(out2, "BadShift"), "BadShift exception raised");
        }

        private static void S21NoShiftEmployee()
        {
            EngineCalculationInput input = EngineFixtures.Input(new DateTime(2024, 7, 1), new DateTime(2024, 7, 7));

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "rest days only");
            Attendance row = output.AttendanceRows[0];
            Check.Equal(EngineFixtures.Friday, row.AttDate, "Friday row");
            Check.Equal("WeeklyRest", row.Status, "rest status");
            Check.Equal(0, EngineFixtures.ExceptionCount(output, "Absent"), "no shift is not absence");
        }

        private static void S22WorkdayOvertime()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(15), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, output.AttendanceRows.Count, "attendance rows");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("Present", row.Status, "status");
            Check.Equal(480, row.MinutesWorked, "worked minutes");
            Check.Equal(120, row.OvertimeMin, "OT beyond 13:00 counted from threshold");
            Check.Equal(1, output.OvertimeRows.Count, "one auto OT row");
            Overtime ot = output.OvertimeRows[0];
            Check.Equal(120, ot.ActualMinutes, "OT minutes");
            Check.Equal(1.5, ot.Rate, "ordinary OT rate");
            Check.Equal("Pending", ot.Status, "pending approval");
            Check.Equal(0, output.Exceptions.Count, "no exceptions");
        }

        private static void S23LateSettlement()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, new DateTime(2024, 7, 1, 8, 1, 0), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(13), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            AttendanceException exc = EngineFixtures.ExceptionOf(output, "LateSettlement");
            Check.True(exc != null, "LateSettlement exception");
            Check.Equal(61, exc.ExcValue ?? -1, "settlement late minutes");
            Check.Equal(0, EngineFixtures.ExceptionCount(output, "Late"), "not counted as ordinary Late");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("Late", row.Status, "status");
            Check.Equal(61, row.LateMinutes, "row late minutes");
        }

        private static void S24MonthlyLateAllowance()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, new DateTime(2024, 7, 7));
            DateTime[] days = new DateTime[]
            {
                EngineFixtures.Monday, EngineFixtures.Tuesday, EngineFixtures.Wednesday,
                new DateTime(2024, 7, 4), EngineFixtures.Saturday, new DateTime(2024, 7, 7)
            };
            foreach (DateTime day in days)
            {
                EngineFixtures.AddCell(input, day, 1);
                EngineFixtures.AddPunch(input, day.AddHours(7).AddMinutes(31), 0);
                EngineFixtures.AddPunch(input, day.AddHours(13).AddMinutes(5), 1);
            }
            input.Rules.MonthlyLateAllowanceMin = 100;

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(7, output.AttendanceRows.Count, "six workday rows + Friday rest row");
            Attendance restRow = EngineFixtures.RowFor(output, EngineFixtures.Friday);
            Check.True(restRow != null && restRow.Status == "WeeklyRest", "Friday stays WeeklyRest");
            Check.Equal(6, EngineFixtures.ExceptionCount(output, "Late"), "six late incidents");
            Check.Equal(1, EngineFixtures.ExceptionCount(output, "LateAllowanceExceeded"), "cap flagged once");
            AttendanceException exc = EngineFixtures.ExceptionOf(output, "LateAllowanceExceeded");
            Check.True(exc != null, "LateAllowanceExceeded exception");
            Check.Equal(124, exc.ExcValue ?? -1, "running total on the crossing day");
            Check.True(exc.AttDate.HasValue && exc.AttDate.Value == new DateTime(2024, 7, 4), "flagged on the 4th late day");
        }

        private static void S25MissingPunchWithLate()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, new DateTime(2024, 7, 1, 7, 45, 0), 0);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Check.Equal(1, EngineFixtures.ExceptionCount(output, "MissingPunch"), "MissingPunch exception");
            AttendanceException late = EngineFixtures.ExceptionOf(output, "Late");
            Check.True(late != null, "Late exception raised alongside MissingPunch");
            Check.Equal(45, late.ExcValue ?? -1, "late minutes");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("MissingPunch", row.Status, "status");
            Check.Equal(45, row.LateMinutes, "row late minutes");
        }

        private static void S26LeaveWithPunch()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            LeaveRequest leave = new LeaveRequest();
            leave.EmployeeId = 1;
            leave.StartDate = EngineFixtures.Monday;
            leave.EndDate = EngineFixtures.Monday;
            input.ApprovedLeaves.Add(leave);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(7), 0);
            EngineFixtures.AddPunch(input, EngineFixtures.Monday.AddHours(13), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("Leave", row.Status, "approved leave wins the day");
            Check.Equal(1, EngineFixtures.ExceptionCount(output, "LeaveWithPunch"), "LeaveWithPunch exception");
            Check.True(EngineFixtures.ExceptionOf(output, "LeaveWithPunch") != null, "LeaveWithPunch raised");
        }

        private static void S27LateAndEarlyLeaveTogether()
        {
            EngineCalculationInput input = EngineFixtures.Input(EngineFixtures.Monday, EngineFixtures.Monday);
            EngineFixtures.AddCell(input, EngineFixtures.Monday, 1);
            EngineFixtures.AddPunch(input, new DateTime(2024, 7, 1, 7, 45, 0), 0);
            EngineFixtures.AddPunch(input, new DateTime(2024, 7, 1, 12, 30, 0), 1);

            EngineCalculationOutput output = AttendanceEngine.Calculate(input);

            AttendanceException late = EngineFixtures.ExceptionOf(output, "Late");
            Check.True(late != null && late.ExcValue == 45, "Late 45 exception");
            AttendanceException early = EngineFixtures.ExceptionOf(output, "EarlyLeave");
            Check.True(early != null && early.ExcValue == 30, "EarlyLeave 30 exception");
            Attendance row = EngineFixtures.RowFor(output, EngineFixtures.Monday);
            Check.Equal("Late", row.Status, "late takes the status");
            Check.Equal(45, row.LateMinutes, "row late minutes");
            Check.Equal(30, row.EarlyLeaveMinutes, "row early minutes");
        }

        private static PublicHoliday Holiday(DateTime date, bool recurring)
        {
            PublicHoliday holiday = new PublicHoliday();
            holiday.HolidayDate = date;
            holiday.IsRecurring = recurring;
            holiday.HolidayName = "Test holiday";
            return holiday;
        }
    }
}
