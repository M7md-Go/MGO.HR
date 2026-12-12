using System;
using System.Collections.Generic;

namespace HR.BLL.LeaveEngine
{
    /// <summary>
    /// Casual (\u0639\u0627\u0631\u0636\u0629) leave calculator - prompt section 8. Completely
    /// independent from the ordinary rules: weekly-rest days and official
    /// holidays NEVER count and NEVER deduct (8.2), the maximum per single
    /// request counts only ENTITLED days (default 2, policy-configurable),
    /// and the ordinary rejection-on-shifted-rest rule is deliberately NOT
    /// imported (8.3) - the casual policy is separate.
    /// </summary>
    public static class CasualLeaveCalculator
    {
        public static CasualLeaveResult Calculate(IList<LeaveDayInput> days, LeavePolicy policy)
        {
            CasualLeaveResult result = new CasualLeaveResult();
            result.Allowed = true;
            if (days == null || days.Count == 0)
            {
                result.Allowed = false;
                result.RejectReason = "\u0644\u0627 \u062a\u0648\u062c\u062f \u0623\u064a\u0627\u0645 \u0641\u064a \u0641\u062a\u0631\u0629 \u0627\u0644\u0625\u062c\u0627\u0632\u0629.";
                return result;
            }
            for (int i = 0; i < days.Count; i++)
            {
                LeaveDayInput raw = days[i];
                LeaveDayAnalysis day = new LeaveDayAnalysis();
                day.Date = raw.Date;
                LeaveDayKind kind = OrdinaryLeaveCalculator.Classify(raw);
                day.Kind = kind;
                switch (kind)
                {
                    case LeaveDayKind.WorkDay:
                        day.Deduction = 1m;
                        result.EntitledDays += 1m;
                        day.Note = "\u064a\u0648\u0645 \u0639\u0645\u0644 \u0645\u0633\u062a\u062d\u0642 \u2014 \u064a\u062e\u0635\u0645 \u0645\u0646 \u0631\u0635\u064a\u062f \u0627\u0644\u0639\u0627\u0631\u0636\u0629.";
                        break;
                    case LeaveDayKind.WeeklyRest:
                        day.Deduction = 0m;
                        result.ExcludedRestDays++;
                        day.Note = "\u0631\u0627\u062d\u0629 \u0623\u0633\u0628\u0648\u0639\u064a\u0629 \u2014 \u0644\u0627 \u062a\u064f\u0639\u062f \u064a\u0648\u0645\u064b\u0627 \u0645\u0633\u062a\u062d\u0642\u064b\u0627 \u0648\u0644\u0627 \u062a\u062e\u0635\u0645.";
                        break;
                    case LeaveDayKind.PublicHoliday:
                        day.Deduction = 0m;
                        result.ExcludedHolidayDays++;
                        day.Note = "\u0639\u0637\u0644\u0629 \u0631\u0633\u0645\u064a\u0629 \u2014 \u0644\u0627 \u062a\u064f\u0639\u062f \u064a\u0648\u0645\u064b\u0627 \u0645\u0633\u062a\u062d\u0642\u064b\u0627 \u0648\u0644\u0627 \u062a\u062e\u0635\u0645.";
                        break;
                    default:
                        // rest/holiday carrying a work shift: for casual leave the
                        // day still counts as an entitled working day (8.3 - the
                        // ordinary hard rejection is NOT imported here).
                        day.Deduction = 1m;
                        result.EntitledDays += 1m;
                        day.Note = "\u064a\u0648\u0645 \u0639\u0645\u0644 \u0645\u0633\u062a\u062d\u0642 \u2014 \u064a\u062e\u0635\u0645 \u0645\u0646 \u0631\u0635\u064a\u062f \u0627\u0644\u0639\u0627\u0631\u0636\u0629.";
                        break;
                }
                result.Days.Add(day);
            }
            result.CalendarDays = days.Count;
            if (result.EntitledDays > policy.CasualMaxDays)
            {
                result.Allowed = false;
                result.EntitledDays = 0m;
                result.RejectReason = "\u0627\u0644\u0625\u062c\u0627\u0632\u0629 \u0627\u0644\u0639\u0627\u0631\u0636\u0629 \u0623\u0642\u0635\u0649 \u062d\u062f\u064b\u0627 " + policy.CasualMaxDays +
                    " \u064a\u0648\u0645 \u0645\u0633\u062a\u062d\u0642 \u0641\u064a \u0627\u0644\u0645\u0631\u0629 \u0627\u0644\u0648\u0627\u062d\u062f\u0629 \u2014 \u0627\u0644\u0645\u0637\u0644\u0648\u0628: " + result.EntitledDays +
                    " \u064a\u0648\u0645 \u0645\u0633\u062a\u062d\u0642 (\u0627\u0644\u0623\u064a\u0627\u0645 \u0627\u0644\u062a\u0642\u0648\u064a\u0645\u064a\u0629: " + result.CalendarDays +
                    "\u060c \u0645\u0633\u062a\u062b\u0646\u0649 \u0631\u0627\u062d\u0627\u062a: " + result.ExcludedRestDays +
                    "\u060c \u0645\u0633\u062a\u062b\u0646\u0649 \u0639\u0637\u0644\u0627\u062a: " + result.ExcludedHolidayDays + ").";
            }
            result.PolicySnapshot = policy.Snapshot();
            return result;
        }
    }
}
