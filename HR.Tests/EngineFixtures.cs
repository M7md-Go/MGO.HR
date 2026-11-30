using System;
using System.Collections.Generic;
using HR.Entities;
using HR.Services;

namespace HR.Tests
{
    /// <summary>Shared in-memory fixtures for AttendanceEngine scenarios (no database).</summary>
    internal static class EngineFixtures
    {
        internal static readonly DateTime Monday = new DateTime(2024, 7, 1);
        internal static readonly DateTime Tuesday = new DateTime(2024, 7, 2);
        internal static readonly DateTime Wednesday = new DateTime(2024, 7, 3);
        internal static readonly DateTime Friday = new DateTime(2024, 7, 5);
        internal static readonly DateTime Saturday = new DateTime(2024, 7, 6);

        internal static EngineRules DefaultRules()
        {
            EngineRules rules = new EngineRules();
            rules.GraceMinutesLate = 30;
            rules.MaxAllowedLatePerIncident = 60;
            rules.MonthlyLateAllowanceMin = 360;
            rules.GraceMinutesEarlyLeave = 15;
            rules.DuplicatePunchWindowMin = 1;
            rules.OvertimeThresholdMin = 30;
            rules.OvertimeRate = 1.5;
            rules.HolidayOvertimeRate = 2.0;
            rules.MaxContinuousWorkHours = 24;
            rules.RestDays = new List<DayOfWeek>();
            rules.RestDays.Add(DayOfWeek.Friday);
            rules.RestCrossMidnightHours = 4;
            return rules;
        }

        internal static Shift DayShift()
        {
            return Shift(1, "M", "07:00", "13:00", false);
        }

        internal static Shift NightShift()
        {
            return Shift(2, "L", "22:00", "06:00", true);
        }

        internal static Shift RestShift()
        {
            return Shift(3, "FR", "00:00", "00:00", false);
        }

        private static Shift Shift(int id, string code, string start, string end, bool crossDay)
        {
            Shift shift = new Shift();
            shift.ShiftId = id;
            shift.ShiftCode = code;
            shift.StartTime = start;
            shift.EndTime = end;
            shift.CrossDay = crossDay;
            shift.BreakMinutes = 0;
            shift.RequireCheck = true;
            return shift;
        }

        internal static EngineCalculationInput Input(DateTime from, DateTime to)
        {
            EngineCalculationInput input = new EngineCalculationInput();
            input.FromDate = from;
            input.ToDate = to;

            Employee employee = new Employee();
            employee.EmployeeId = 1;
            input.Employees = new List<Employee>();
            input.Employees.Add(employee);

            input.ScheduleCells = new Dictionary<int, Dictionary<long, int>>();
            input.ScheduleCells[1] = new Dictionary<long, int>();

            input.ShiftIndex = new Dictionary<int, Shift>();
            input.ShiftIndex[1] = DayShift();
            input.ShiftIndex[2] = NightShift();
            input.ShiftIndex[3] = RestShift();

            input.Punches = new List<FingerprintLog>();
            input.ApprovedLeaves = new List<LeaveRequest>();
            input.ApprovedMissions = new List<Mission>();
            input.Holidays = new List<PublicHoliday>();
            input.SkipKeys = new HashSet<string>();
            input.Rules = DefaultRules();
            return input;
        }

        internal static void AddCell(EngineCalculationInput input, DateTime date, int shiftId)
        {
            input.ScheduleCells[1][date.Date.Ticks] = shiftId;
        }

        internal static void AddPunch(EngineCalculationInput input, DateTime time, int? flag)
        {
            input.Punches.Add(Punch(1, time, flag));
        }

        internal static FingerprintLog Punch(int? employeeId, DateTime time, int? flag)
        {
            FingerprintLog punch = new FingerprintLog();
            punch.EmployeeId = employeeId;
            punch.EmpDevCode = employeeId == null ? null : employeeId.Value.ToString();
            punch.LogTime = time;
            punch.InOutFlag = flag;
            return punch;
        }

        internal static Attendance RowFor(EngineCalculationOutput output, DateTime date)
        {
            foreach (Attendance row in output.AttendanceRows)
            {
                if (row.AttDate == date.Date)
                {
                    return row;
                }
            }
            return null;
        }

        internal static int ExceptionCount(EngineCalculationOutput output, string excType)
        {
            int count = 0;
            foreach (AttendanceException row in output.Exceptions)
            {
                if (row.ExcType == excType)
                {
                    count++;
                }
            }
            return count;
        }

        internal static AttendanceException ExceptionOf(EngineCalculationOutput output, string excType)
        {
            foreach (AttendanceException row in output.Exceptions)
            {
                if (row.ExcType == excType)
                {
                    return row;
                }
            }
            return null;
        }
    }
}
