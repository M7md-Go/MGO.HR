using System;
using System.Collections.Generic;

namespace HR.BLL.LeaveEngine
{
    /// <summary>Result of an hourly-permission check (prompt section 12).</summary>
    public class PermissionResult
    {
        public bool Allowed = true;
        public string RejectReason;
        /// <summary>Ordinary-leave days deducted by THIS permission (0 or 1 - can be a fraction by policy).</summary>
        public decimal DeductOrdinaryDays;
        public decimal PoolHoursBefore;   // accumulated hours before this permission
        public decimal PoolHoursAfter;    // accumulated hours after this permission
        public int PermissionsInMonthAfter;
        public List<string> Notes = new List<string>();
        public string PolicySnapshot;
    }

    /// <summary>
    /// Hourly-permission calculator - prompt section 12. Rules:
    ///   - duration bounded by PermissionMinHours..PermissionMaxHours (12.1)
    ///   - at most PermissionMaxPerMonth permissions per calendar month
    ///   - Mode A: the FIRST permission of the month deducts one ordinary day
    ///     immediately; later permissions in the same month deduct nothing
    ///   - Mode B: hours are pooled; every PermissionHoursPerDay hours crossed
    ///     deduct one ordinary day (only the newly crossed boundaries count)
    /// The mode is captured per permission when recorded (12.3) - changing the
    /// mode later NEVER re-interprets historical permissions.
    /// </summary>
    public static class PermissionCalculator
    {
        /// <summary>
        /// priorHours: sum of durations of the permissions already recorded for
        /// the month under the CURRENT mode's pool semantics. priorCount:
        /// number of permissions already recorded this month. requestedHours:
        /// duration of the new permission.
        /// </summary>
        public static PermissionResult Calculate(decimal requestedHours, int priorCount,
            decimal priorHours, LeavePolicy policy)
        {
            // legacy overload keeps the ORIGINAL semantics: the exceed branch
            // follows the policy flag itself
            return Calculate(requestedHours, priorCount, priorHours, policy,
                policy != null && policy.PermissionAllowExceedWithPrivilege);
        }

        /// <summary>Full overload: allowExceed = the policy branch where a
        /// specially privileged user may register beyond the monthly count cap
        /// (rule 12.3 "السماح بتجاوز الحد بصلاحية خاصة").</summary>
        public static PermissionResult Calculate(decimal requestedHours, int priorCount,
            decimal priorHours, LeavePolicy policy, bool allowExceed)
        {
            PermissionResult result = new PermissionResult();
            int maxPerMonth = policy != null ? policy.PermissionMaxPerMonth : 3;
            decimal minHours = policy != null ? policy.PermissionMinHours : 1m;
            decimal maxHours = policy != null ? policy.PermissionMaxHours : 2m;
            decimal hoursPerDay = policy != null ? policy.PermissionHoursPerDay : 6m;
            bool modeA = policy != null && policy.PermissionModeA;
            result.PolicySnapshot = policy == null ? "" : policy.Snapshot();
            result.PoolHoursBefore = priorHours;
            result.PermissionsInMonthAfter = priorCount + 1;

            if (requestedHours < minHours)
            {
                result.Allowed = false;
                result.RejectReason = "\u062d\u062f\u064f \u0627\u0644\u0625\u0630\u0646 \u0627\u0644\u0623\u062f\u0646\u0649 " + minHours + " \u0633\u0627\u0639\u0629 \u2014 \u0627\u0644\u0645\u0637\u0644\u0648\u0628: " + requestedHours + " \u0633\u0627\u0639\u0629.";
                return result;
            }
            if (requestedHours > maxHours)
            {
                result.Allowed = false;
                result.RejectReason = "\u062d\u062f\u064f \u0627\u0644\u0625\u0630\u0646 \u0627\u0644\u0623\u0642\u0635\u0649 " + maxHours + " \u0633\u0627\u0639\u0629 \u2014 \u0627\u0644\u0645\u0637\u0644\u0648\u0628: " + requestedHours + " \u0633\u0627\u0639\u0629.";
                return result;
            }
            if (priorCount >= maxPerMonth && !allowExceed)
            {
                result.Allowed = false;
                result.RejectReason = "\u0627\u0644\u062d\u062f \u0627\u0644\u0623\u0642\u0635\u0649 " + maxPerMonth + " \u0625\u0630\u0646\u0627\u062a \u0641\u064a \u0627\u0644\u0634\u0647\u0631 \u2014 \u0644\u0642\u062f \u062a\u0645 \u062a\u0633\u062c\u064a\u0644 " + priorCount + " \u0625\u0630\u0646\u0627\u062a.";
                return result;
            }
            if (allowExceed && priorCount >= maxPerMonth)
            {
                result.Notes.Add("\u062a\u062c\u0627\u0648\u0632 \u0627\u0644\u062d\u062f \u0627\u0644\u0634\u0647\u0631\u064a \u0628\u0635\u0644\u0627\u062d\u064a\u0629 \u062e\u0627\u0635\u0629.");
            }

            result.PoolHoursAfter = priorHours + requestedHours;
            if (modeA)
            {
                // Mode A: only the FIRST permission of the month deducts one day
                if (priorCount == 0)
                {
                    result.DeductOrdinaryDays = 1m;
                    result.Notes.Add("\u0627\u0644\u0646\u0645\u0637 A: \u0623\u0648\u0644 \u0625\u0630\u0646 \u0641\u064a \u0627\u0644\u0634\u0647\u0631 \u064a\u062e\u0635\u0645 \u064a\u0648\u0645\u064b\u0627 \u0645\u0646 \u0631\u0635\u064a\u062f \u0627\u0644\u0627\u0639\u062a\u064a\u0627\u062f\u064a\u0629.");
                }
                else
                {
                    result.DeductOrdinaryDays = 0m;
                    result.Notes.Add("\u0627\u0644\u0646\u0645\u0637 A: \u0644\u0627 \u062e\u0635\u0645 \u0625\u0636\u0627\u0641\u064a \u2014 \u0627\u0644\u062e\u0635\u0645 \u062a\u0645 \u0639\u0644\u0649 \u0623\u0648\u0644 \u0625\u0630\u0646 \u0641\u064a \u0627\u0644\u0634\u0647\u0631.");
                }
            }
            else
            {
                // Mode B: pool hours; each crossed PermissionHoursPerDay boundary deducts one day
                decimal before = hoursPerDay > 0m ? Math.Floor(priorHours / hoursPerDay) : 0m;
                decimal after = hoursPerDay > 0m ? Math.Floor(result.PoolHoursAfter / hoursPerDay) : 0m;
                result.DeductOrdinaryDays = after - before;
                if (result.DeductOrdinaryDays > 0m)
                {
                    result.Notes.Add("\u0627\u0644\u0646\u0645\u0637 B: \u062a\u062c\u0627\u0648\u0632 \u0627\u0644\u062a\u062c\u0645\u0639 " + (after * hoursPerDay) +
                        " \u0633\u0627\u0639\u0629 \u2014 \u062e\u0635\u0645 " + result.DeductOrdinaryDays + " \u064a\u0648\u0645 \u0645\u0646 \u0631\u0635\u064a\u062f \u0627\u0644\u0627\u0639\u062a\u064a\u0627\u062f\u064a\u0629.");
                }
                else
                {
                    result.Notes.Add("\u0627\u0644\u0646\u0645\u0637 B: \u0627\u0644\u062a\u062c\u0645\u0639 \u0627\u0644\u062d\u0627\u0644\u064a " + result.PoolHoursAfter + " \u0633\u0627\u0639\u0629 \u2014 \u0644\u0627 \u064a\u062e\u0635\u0645 \u064a\u0648\u0645 \u0628\u0639\u062f.");
                }
            }
            return result;
        }
    }
}
