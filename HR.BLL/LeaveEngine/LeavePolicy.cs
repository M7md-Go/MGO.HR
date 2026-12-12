using System;
using System.Collections.Generic;

namespace HR.BLL.LeaveEngine
{
    /// <summary>
    /// Policy bag for the leave engine - prompt sections 6.4, 7, 8, 9, 10, 11, 12.
    /// Plain class with SAFETY defaults only; the BLL layer fills it from
    /// SettingsBLL keys (e.g. "Leave.CasualMaxDays") so every variable rule is
    /// configurable and NO policy number is a constant inside the calculators.
    /// Deliberately has no dependency on SettingsBLL (or any other layer) so the
    /// engine stays pure and unit-testable without a database.
    /// </summary>
    public class LeavePolicy
    {
        // ---- Ordinary leave (section 7) ----
        /// <summary>7.2 case 4: official holiday without a shift is excluded (deducts 0).</summary>
        public bool OrdinaryHolidayExcluded = true;
        /// <summary>7.3 decisive rejection when rest/holiday carries a work shift.</summary>
        public bool OrdinaryRejectShiftedRest = true;
        /// <summary>6.4 rounding applied to the ordinary deduction total.</summary>
        public DayRounding OrdinaryRounding = DayRounding.KeepFraction;

        // ---- Casual leave (section 8) ----
        /// <summary>8.1 maximum ENTITLED days per single casual request (default 2).</summary>
        public decimal CasualMaxDays = 2m;
        /// <summary>6.4 rounding applied to the casual entitled-days total.</summary>
        public DayRounding CasualRounding = DayRounding.KeepFraction;

        // ---- Sick leave (section 9) ----
        /// <summary>9.3 cycle length in days (default 360, renewable every cycleYears years).</summary>
        public int SickCycleDays = 360;
        /// <summary>9.3 cycle renewal period in years from the first work date.</summary>
        public int SickCycleYears = 3;
        /// <summary>9.4 slab 1 length (full pay) in days.</summary>
        public int SickSlab1Days = 90;
        /// <summary>9.4 slab 2 length (75% pay) in days.</summary>
        public int SickSlab2Days = 90;
        /// <summary>9.4 slab 1 pay percentage (0-100).</summary>
        public decimal SickSlab1PayPct = 100m;
        /// <summary>9.4 slab 2 pay percentage (0-100).</summary>
        public decimal SickSlab2PayPct = 75m;
        /// <summary>9.4 slab 3 pay percentage when the employee is UNDER the age limit.</summary>
        public decimal SickSlab3PayPctUnderFifty = 50m;
        /// <summary>9.4 slab 3 pay percentage when the employee is 50 or older.</summary>
        public decimal SickSlab3PayPctFiftyPlus = 75m;
        /// <summary>9.4 age limit (in whole years) separating the two slab-3 rates.</summary>
        public int SickAgeLimitYears = 50;

        // ---- Long leaves (section 10) - calendar days, no rest/holiday exclusions ----
        /// <summary>10.2 maternity leave duration per use, in months.</summary>
        public int MaternityMonths = 4;
        /// <summary>10.2 maternity leave maximum uses over the whole service.</summary>
        public int MaternityMaxUses = 3;
        /// <summary>10.3 childcare leave maximum single period, in months.</summary>
        public int ChildcareMaxMonths = 24;
        /// <summary>10.3 childcare leave cumulative maximum over the whole service, in months.</summary>
        public int ChildcareCumulativeMonths = 72;
        /// <summary>10.4 hajj leave duration in days.</summary>
        public int HajjDays = 30;
        /// <summary>10.4 hajj leave maximum uses (once over the whole service).</summary>
        public int HajjMaxUses = 1;

        // ---- Part-time / entitlement (sections 6 + 11) ----
        /// <summary>11.1 DEFAULT part-time entitlement ratio; the real ratio is stored
        /// PER PERIOD in the period record - this default is only a seed value.</summary>
        public decimal PartTimeDefaultRatio = 0.65m;

        // ---- Permissions / hourly passes (section 12) ----
        /// <summary>12.1 maximum permissions per calendar month.</summary>
        public int PermissionMaxPerMonth = 3;
        /// <summary>12.1 minimum permission duration in hours.</summary>
        public decimal PermissionMinHours = 1m;
        /// <summary>12.1 maximum permission duration in hours.</summary>
        public decimal PermissionMaxHours = 2m;
        /// <summary>12.2 hours pool that equals ONE ordinary-leave day.</summary>
        public decimal PermissionHoursPerDay = 6m;
        /// <summary>12.2 deduction mode: A = deduct from the first permission, B = pool hours.</summary>
        public bool PermissionModeA = false;
        /// <summary>12.3 allow exceeding the monthly cap with a special privilege.</summary>
        public bool PermissionAllowExceedWithPrivilege = false;

        // ---- Carry forward (section 5.5) ----
        /// <summary>5.5 maximum days carried to the next fiscal year per balance type code.</summary>
        public decimal CarryForwardMaxDays;
        /// <summary>5.5 whether carry forward is allowed at all.</summary>
        public bool CarryForwardAllowed = false;

        /// <summary>
        /// Snapshot string stored WITH every calculation result so any historical
        /// decision can be audited against the exact policy values used at the
        /// time (prompt 22.1 - policy versioning snapshot).
        /// </summary>
        public string Snapshot()
        {
            return "Ordinary:HolidayExcluded=" + OrdinaryHolidayExcluded +
                   ";RejectShiftedRest=" + OrdinaryRejectShiftedRest +
                   ";CasualMax=" + CasualMaxDays +
                   ";Sick:Cycle=" + SickCycleDays + "/" + SickCycleYears + "y" +
                   ";Slabs=" + SickSlab1Days + "@" + SickSlab1PayPct + "%," +
                   SickSlab2Days + "@" + SickSlab2PayPct + "%," +
                   (100 - SickSlab1Days - SickSlab2Days) + "@" +
                   "Age" + SickAgeLimitYears +
                   ";Long:Maternity=" + MaternityMonths + "m x" + MaternityMaxUses +
                   ";Childcare=" + ChildcareMaxMonths + "m x(Cum " + ChildcareCumulativeMonths + "m)" +
                   ";Hajj=" + HajjDays + "d x" + HajjMaxUses +
                   ";Perm:" + PermissionMaxPerMonth + "/m," +
                   PermissionMinHours + "-" + PermissionMaxHours + "h," +
                   PermissionHoursPerDay + "h=1d,Mode=" + (PermissionModeA ? "A" : "B") +
                   ";CarryFwd=" + (CarryForwardAllowed ? "Max " + CarryForwardMaxDays + "d" : "Disabled");
        }

        /// <summary>
        /// Default policy - same values as the field initializers. Kept as an
        /// explicit factory so tests and callers can build a policy in one call.
        /// </summary>
        public static LeavePolicy CreateDefault()
        {
            return new LeavePolicy();
        }
    }
}
