using System;
using System.Collections.Generic;

namespace HR.BLL.LeaveEngine
{
    /// <summary>Result of a carry-forward decision for one balance (prompt 5.5).</summary>
    public class CarryForwardResult
    {
        public bool Allowed = true;
        public string RejectReason;
        public decimal RemainingDays;     // balance at the fiscal-year cut
        public decimal CarriedDays;       // moved to the new year (after cap/fraction policy)
        public decimal ExpiredDays;       // lost above the cap
        public DateTime ExpiryDate;       // when the carried balance expires (5.5)
        public List<string> Notes = new List<string>();
        public string PolicySnapshot;
    }

    /// <summary>
    /// Carry-forward calculator - prompt 5.5. Rules are ALL policy-driven:
    /// allowed switch, maximum carried days, expiry date and the fraction
    /// rounding - no constants inside the code. The old-first consumption
    /// PRIORITY is enforced at deduction time by consuming the carry-forward
    /// pool BEFORE the current-year balance when the policy says so.
    /// </summary>
    public static class CarryForwardCalculator
    {
        /// <summary>
        /// remainingDays: the employee's leftover balance at the end of the old
        /// fiscal year. expiryDate: configured expiry of the carried pool
        /// (DateTime.MinValue when the policy sets none).
        /// </summary>
        public static CarryForwardResult Calculate(decimal remainingDays, bool allowed,
            decimal maxDays, DateTime expiryDate, DayRounding fractionPolicy, LeavePolicy policy)
        {
            CarryForwardResult result = new CarryForwardResult();
            result.RemainingDays = remainingDays;
            result.ExpiryDate = expiryDate;
            result.PolicySnapshot = policy == null ? "" : policy.Snapshot();
            if (!allowed)
            {
                result.CarriedDays = 0m;
                result.ExpiredDays = remainingDays > 0m ? remainingDays : 0m;
                result.Notes.Add("\u0627\u0644\u062a\u0631\u062d\u064a\u0644 \u0645\u0639\u0637\u0651\u0644 \u062d\u0633\u0628 \u0627\u0644\u0633\u064a\u0627\u0633\u0629 \u2014 \u064a\u062a\u0633\u0627\u0642\u0637 \u0627\u0644\u0631\u0635\u064a\u062f \u0627\u0644\u0645\u062a\u0628\u0642\u064a \u0645\u0646 \u0627\u0644\u0633\u0646\u0629 \u0627\u0644\u0633\u0627\u0628\u0642\u0629.");
                return result;
            }
            if (remainingDays <= 0m)
            {
                result.CarriedDays = 0m;
                result.ExpiredDays = 0m;
                return result;
            }
            decimal carried = remainingDays;
            if (maxDays >= 0m && carried > maxDays)
            {
                carried = maxDays;
                result.ExpiredDays = remainingDays - carried;
                result.Notes.Add("\u062a\u0645 \u062d\u062f \u0627\u0644\u0631\u0635\u064a\u062f \u0627\u0644\u0645\u0631\u062d\u0651\u0644 \u0628\u0627\u0644\u062d\u062f \u0627\u0644\u0623\u0642\u0635\u0649 (" + maxDays +
                    " \u064a\u0648\u0645\u064b\u0627) \u2014 \u0633\u0627\u0642\u0637: " + result.ExpiredDays + " \u064a\u0648\u0645.");
            }
            result.CarriedDays = Rounding.Apply(carried, fractionPolicy);
            if (result.CarriedDays < 0m) { result.CarriedDays = 0m; }
            if (result.ExpiredDays < 0m) { result.ExpiredDays = 0m; }
            return result;
        }
    }
}
