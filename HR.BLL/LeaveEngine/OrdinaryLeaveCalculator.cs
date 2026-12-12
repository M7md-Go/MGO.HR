using System;
using System.Collections.Generic;

namespace HR.BLL.LeaveEngine
{
    /// <summary>
    /// Ordinary (annual) leave calculator - prompt section 7. Analyses EVERY
    /// calendar day of the period and applies the five deduction cases plus the
    /// decisive rejection rule 7.3:
    ///   workday                     -> deducts 1
    ///   weekly rest, no work shift  -> deducts 1 (it is part of the connected leave)
    ///   weekly rest WITH work shift -> REJECT the whole request
    ///   official holiday, no shift  -> excluded (deducts 0)
    ///   official holiday WITH shift -> REJECT the whole request
    /// The rejection happens here in the ENGINE, never only in the UI.
    /// </summary>
    public static class OrdinaryLeaveCalculator
    {
        public static OrdinaryLeaveResult Calculate(IList<LeaveDayInput> days, LeavePolicy policy)
        {
            OrdinaryLeaveResult result = new OrdinaryLeaveResult();
            result.Allowed = true;
            if (days == null || days.Count == 0)
            {
                result.Allowed = false;
                result.RejectReason = "\u0644\u0627 \u062a\u0648\u062c\u062f \u0623\u064a\u0627\u0645 \u0641\u064a \u0641\u062a\u0631\u0629 \u0627\u0644\u0625\u062c\u0627\u0632\u0629.";
                return result;
            }
            List<string> blockers = new List<string>();
            for (int i = 0; i < days.Count; i++)
            {
                LeaveDayInput raw = days[i];
                LeaveDayAnalysis day = new LeaveDayAnalysis();
                day.Date = raw.Date;
                day.Kind = Classify(raw);
                switch (day.Kind)
                {
                    case LeaveDayKind.WorkDay:
                        day.Deduction = 1m;
                        day.Note = "\u064a\u0648\u0645 \u0639\u0645\u0644 \u0639\u0627\u062f\u064a \u2014 \u064a\u062e\u0635\u0645 \u064a\u0648\u0645\u064b\u0627.";
                        result.WorkDays++;
                        break;
                    case LeaveDayKind.WeeklyRest:
                        day.Deduction = 1m;
                        day.Note = "\u064a\u0648\u0645 \u0631\u0627\u062d\u0629 \u0623\u0633\u0628\u0648\u0639\u064a\u0629 \u0628\u0644\u0627 \u0648\u0631\u062f\u064a\u0629 \u0639\u0645\u0644 \u2014 \u064a\u062f\u062e\u0644 \u0641\u064a \u0627\u0644\u0625\u062c\u0627\u0632\u0629 \u0627\u0644\u0645\u062a\u0635\u0644\u0629 \u0648\u064a\u062e\u0635\u0645 \u064a\u0648\u0645\u064b\u0627.";
                        result.WeeklyRestDays++;
                        break;
                    case LeaveDayKind.PublicHoliday:
                        day.Deduction = policy.OrdinaryHolidayExcluded ? 0m : 1m;
                        day.Note = policy.OrdinaryHolidayExcluded
                            ? "\u0639\u0637\u0644\u0629 \u0631\u0633\u0645\u064a\u0629 \u0628\u0644\u0627 \u0648\u0631\u062f\u064a\u0629 \u2014 \u0645\u0633\u062a\u062b\u0646\u0627\u0629 \u0645\u0646 \u0627\u0644\u062e\u0635\u0645."
                            : "\u0639\u0637\u0644\u0629 \u0631\u0633\u0645\u064a\u0629 \u0628\u0644\u0627 \u0648\u0631\u062f\u064a\u0629 \u2014 \u062a\u062e\u0635\u0645 \u0648\u0641\u0642 \u0627\u0644\u0633\u064a\u0627\u0633\u0629.";
                        result.HolidayDays++;
                        break;
                    case LeaveDayKind.WeeklyRestWithShift:
                        day.Deduction = 0m;
                        day.BlocksOrdinary = true;
                        day.Note = "\u064a\u0648\u0645 \u0631\u0627\u062d\u0629 \u0623\u0633\u0628\u0648\u0639\u064a\u0629 \u0639\u0644\u064a\u0647 \u0648\u0631\u062f\u064a\u0629 \u0639\u0645\u0644 (" + SafeCode(raw) + ") \u2014 \u0645\u0627\u0646\u0639 \u0644\u0644\u0637\u0644\u0628.";
                        blockers.Add(raw.Date.ToString("yyyy-MM-dd") + " (\u0631\u0627\u062d\u0629 \u0623\u0633\u0628\u0648\u0639\u064a\u0629 \u0639\u0644\u064a\u0647\u0627 \u0648\u0631\u062f\u064a\u0629: " + SafeCode(raw) + ")");
                        break;
                    case LeaveDayKind.PublicHolidayWithShift:
                        day.Deduction = 0m;
                        day.BlocksOrdinary = true;
                        day.Note = "\u0639\u0637\u0644\u0629 \u0631\u0633\u0645\u064a\u0629 \u0639\u0644\u064a\u0647\u0627 \u0648\u0631\u062f\u064a\u0629 \u0639\u0645\u0644 (" + SafeCode(raw) + ") \u2014 \u0645\u0627\u0646\u0639 \u0644\u0644\u0637\u0644\u0628.";
                        blockers.Add(raw.Date.ToString("yyyy-MM-dd") + " (\u0639\u0637\u0644\u0629 \u0631\u0633\u0645\u064a\u0629 \u0639\u0644\u064a\u0647\u0627 \u0648\u0631\u062f\u064a\u0629: " + SafeCode(raw) + ")");
                        break;
                }
                result.DeductedDays += day.Deduction;
                result.Days.Add(day);
            }
            result.CalendarDays = days.Count;
            if (policy.OrdinaryRejectShiftedRest && blockers.Count > 0)
            {
                result.Allowed = false;
                result.DeductedDays = 0m;
                result.RejectReason = "\u064a\u062d\u062a\u0648\u064a \u0637\u0644\u0628 \u0627\u0644\u0625\u062c\u0627\u0632\u0629 \u0639\u0644\u0649 \u0623\u064a\u0627\u0645 \u0645\u0627\u0646\u0639\u0629 \u2014 \u064a\u064f\u0631\u0641\u0636 \u0627\u0644\u0637\u0644\u0628 \u0628\u0627\u0644\u0643\u0627\u0645\u0644 \u0648\u0644\u0627 \u064a\u064f\u0633\u062a\u062b\u0646\u0649 \u0627\u0644\u064a\u0648\u0645 \u0627\u0644\u0645\u062e\u0627\u0644\u0641 \u0641\u0642\u0637:\n- " +
                    string.Join("\n- ", blockers.ToArray()) +
                    "\n\u0631\u0627\u062c\u0639 \u062c\u062f\u0648\u0644 \u0627\u0644\u0648\u0631\u062f\u064a\u0627\u062a \u0644\u0644\u0641\u062a\u0631\u0629 \u0623\u0648 \u063a\u064a\u0651\u0631 \u062a\u0648\u0627\u0631\u064a\u062e \u0627\u0644\u0625\u062c\u0627\u0632\u0629.";
            }
            result.PolicySnapshot = policy.Snapshot();
            return result;
        }

        /// <summary>Maps raw day facts to a classification (rule 7.1).</summary>
        public static LeaveDayKind Classify(LeaveDayInput raw)
        {
            if (raw.IsPublicHoliday)
            {
                return raw.HasWorkShift ? LeaveDayKind.PublicHolidayWithShift : LeaveDayKind.PublicHoliday;
            }
            if (raw.HasWorkShift)
            {
                // a work shift scheduled on the employee's weekly-rest day
                // makes the day a blocking rest-with-shift day (rule 7.2 case 3)
                return raw.IsRestDayOfWeek ? LeaveDayKind.WeeklyRestWithShift : LeaveDayKind.WorkDay;
            }
            return LeaveDayKind.WeeklyRest;
        }

        private static string SafeCode(LeaveDayInput raw)
        {
            return string.IsNullOrEmpty(raw.ShiftCode) ? "-" : raw.ShiftCode;
        }
    }
}
