using System;
using System.Collections.Generic;

namespace HR.BLL.LeaveEngine
{
    /// <summary>
    /// Central leave-calculation engine (pure domain logic - no database, no UI).
    /// Every calculator in this folder takes plain inputs and returns plain
    /// results so the SAME rules run identically on Access and PostgreSQL and
    /// can be unit-tested without a database. Policy numbers live in
    /// LeavePolicy (settings-backed), never as literals inside calculators.
    /// </summary>

    /// <summary>Classification of one calendar day inside a leave period.</summary>
    public enum LeaveDayKind
    {
        /// <summary>Normal scheduled working day (a real work shift exists).</summary>
        WorkDay = 0,
        /// <summary>Weekly rest day with no work shift (FR cell or unassigned day).</summary>
        WeeklyRest = 1,
        /// <summary>Official (public) holiday with no work shift.</summary>
        PublicHoliday = 2,
        /// <summary>Weekly rest day that nevertheless carries a work shift.</summary>
        WeeklyRestWithShift = 3,
        /// <summary>Official holiday that nevertheless carries a work shift.</summary>
        PublicHolidayWithShift = 4
    }

    /// <summary>Raw facts about one calendar day, produced by the data adapter.</summary>
    public class LeaveDayInput
    {
        public DateTime Date;
        /// <summary>True when a work shift (not FR) is scheduled on the monthly schedule.</summary>
        public bool HasWorkShift;
        /// <summary>Shift code of the scheduled cell (FR = rest cell), or null when unassigned.</summary>
        public string ShiftCode;
        /// <summary>Scheduled shift hours (0 when unknown).</summary>
        public decimal ShiftHours;
        /// <summary>True when the day-of-week is one of the employee's weekly
        /// rest days (Sch.RestDays configuration - the same BR-03 source the
        /// attendance engine uses). A work shift scheduled on such a day makes
        /// the day WeeklyRestWithShift (rule 7.2 case 3).</summary>
        public bool IsRestDayOfWeek;
        /// <summary>True when the day exists in the central PublicHolidays table.</summary>
        public bool IsPublicHoliday;
        public string HolidayName;
    }

    /// <summary>One analysed day of a leave period.</summary>
    public class LeaveDayAnalysis
    {
        public DateTime Date;
        public LeaveDayKind Kind;
        /// <summary>Days deducted from the balance for this day (0, 1, or a fraction).</summary>
        public decimal Deduction;
        /// <summary>True when this day blocks an Ordinary leave request (rule 7.3).</summary>
        public bool BlocksOrdinary;
        /// <summary>Arabic explanation of the classification/decision for this day.</summary>
        public string Note;
    }

    /// <summary>Full result of an Ordinary (annual) leave calculation.</summary>
    public class OrdinaryLeaveResult
    {
        public bool Allowed;
        /// <summary>Total days deducted from the ordinary balance (decimal - may carry policy fractions).</summary>
        public decimal DeductedDays;
        public int CalendarDays;
        public int WorkDays;
        public int WeeklyRestDays;
        public int HolidayDays;
        public List<LeaveDayAnalysis> Days = new List<LeaveDayAnalysis>();
        /// <summary>Arabic rejection reason (null when Allowed).</summary>
        public string RejectReason;
        /// <summary>The policy values used - persisted with the request for later review (rule 22.1).</summary>
        public string PolicySnapshot;
    }

    /// <summary>Result of a Casual leave calculation.</summary>
    public class CasualLeaveResult
    {
        public bool Allowed;
        /// <summary>Days actually consumed (entitled days only - rests and holidays never count).</summary>
        public decimal EntitledDays;
        public int CalendarDays;
        public int ExcludedRestDays;
        public int ExcludedHolidayDays;
        public List<LeaveDayAnalysis> Days = new List<LeaveDayAnalysis>();
        public string RejectReason;
        public string PolicySnapshot;
    }

    /// <summary>Rounding policy for fractional day results (rule 26/section 6.4 - configurable).</summary>
    public enum DayRounding
    {
        KeepFraction = 0,
        NearestHalf = 1,
        NearestQuarter = 2,
        NearestDay = 3,
        Ceiling = 4,
        Floor = 5
    }

    public static class Rounding
    {
        /// <summary>Applies a rounding policy to a fractional day value.</summary>
        public static decimal Apply(decimal value, DayRounding policy)
        {
            switch (policy)
            {
                case DayRounding.NearestHalf:
                    return Math.Round(value * 2m, MidpointRounding.AwayFromZero) / 2m;
                case DayRounding.NearestQuarter:
                    return Math.Round(value * 4m, MidpointRounding.AwayFromZero) / 4m;
                case DayRounding.NearestDay:
                    return Math.Round(value, MidpointRounding.AwayFromZero);
                case DayRounding.Ceiling:
                    return Math.Ceiling(value);
                case DayRounding.Floor:
                    return Math.Floor(value);
                default:
                    return value;
            }
        }
    }
}
