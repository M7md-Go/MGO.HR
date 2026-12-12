using System;
using System.Collections.Generic;

namespace HR.BLL.LeaveEngine
{
    /// <summary>One entitlement segment of the fiscal year (prompt 6.2 / 11.2).</summary>
    public class EntitlementPeriodInput
    {
        public DateTime StartDate;      // inclusive
        public DateTime EndDate;        // inclusive
        /// <summary>Ordinary-leave entitlement ratio for the segment (1.0 full-time, 0.65 part-time, 0 non-entitlement).</summary>
        public decimal OrdinaryRatio;
        /// <summary>Casual-leave entitlement ratio for the segment.</summary>
        public decimal CasualRatio;
        /// <summary>Reason of the change (e.g. full-time, part-time, non-entitlement).</summary>
        public string Reason;
        /// <summary>Source of the decision (document/decision number).</summary>
        public string DecisionSource;
        /// <summary>True for Maternity / Hajj style periods: they NEVER reduce
        /// the entitlement (prompt 6.1) - the covered days keep whatever ratio
        /// other (non-exempt) periods assign, and cannot lower it.</summary>
        public bool ExemptFromReduction;
    }

    /// <summary>One computed slice of the fiscal year after overlap resolution.</summary>
    public class EntitlementSlice
    {
        public DateTime StartDate;
        public DateTime EndDate;
        public int Days;
        public decimal OrdinaryRatio;
        public decimal CasualRatio;
        public string Reason;
        public string DecisionSource;
        public decimal OrdinaryEarned;   // base * days/fiscalDays * ratio (unrounded)
        public decimal CasualEarned;
    }

    /// <summary>Full entitlement result for one employee and one fiscal year.</summary>
    public class EntitlementResult
    {
        public bool Allowed = true;
        public string RejectReason;
        public decimal BaseOrdinaryDays;
        public decimal BaseCasualDays;
        public int FiscalDays;               // days of the fiscal year (365/366)
        public decimal OrdinaryEntitlement;  // unrounded
        public decimal CasualEntitlement;    // unrounded
        public decimal OrdinaryRounded;
        public decimal CasualRounded;
        public List<EntitlementSlice> Slices = new List<EntitlementSlice>();
        public List<string> Notes = new List<string>();
        public string PolicySnapshot;
    }

    /// <summary>
    /// Annual entitlement calculator - prompt section 6 + 11. Independent from
    /// the deduction engine (6): other leave kinds never deduct directly from
    /// the ordinary/casual balances; they only reduce the ANNUAL ENTITLEMENT
    /// through non-entitlement periods, except Maternity and Hajj which are
    /// fully exempt (6.1). Overlapping periods are merged so a day of
    /// non-entitlement is never counted twice (6.3): each fiscal day is
    /// resolved ONCE, taking the HIGHEST ratio among the overlapping
    /// non-exempt periods (documented, deterministic tie-break).
    /// entitlement = base x SUM(segmentDays / fiscalDays x ratio).
    /// </summary>
    public static class EntitlementCalculator
    {
        /// <summary>
        /// fiscalStart/fiscalEnd bound the fiscal year (inclusive). baseOrdinaryDays
        /// and baseCasualDays are the full-year balances set by the administration
        /// (5.2). periods must cover the parts of the year where the employee's
        /// state deviates from full-time; uncovered days default to full ratio 1.
        /// </summary>
        public static EntitlementResult Calculate(
            DateTime fiscalStart, DateTime fiscalEnd,
            decimal baseOrdinaryDays, decimal baseCasualDays,
            IList<EntitlementPeriodInput> periods, LeavePolicy policy)
        {
            EntitlementResult result = new EntitlementResult();
            result.BaseOrdinaryDays = baseOrdinaryDays;
            result.BaseCasualDays = baseCasualDays;
            result.PolicySnapshot = policy == null ? "" : policy.Snapshot();
            if (fiscalEnd < fiscalStart)
            {
                result.Allowed = false;
                result.RejectReason = "\u0646\u0637\u0627\u0642 \u0627\u0644\u0633\u0646\u0629 \u0627\u0644\u0645\u0627\u0644\u064a\u0629 \u063a\u064a\u0631 \u0635\u0627\u0644\u062d.";
                return result;
            }
            result.FiscalDays = DaysInclusive(fiscalStart, fiscalEnd);

            // per-day ratio map (anti-double-count 6.3): one resolved ratio per day.
            // Sentinel -1 means "no period claimed this day yet" - a 0-ratio
            // (no-entitlement) period MUST still win the day, so 1m cannot be
            // the default during resolution; uncovered days fall back to 1m below.
            decimal[] ordDay = new decimal[result.FiscalDays];
            decimal[] casDay = new decimal[result.FiscalDays];
            string[] reason = new string[result.FiscalDays];
            string[] source = new string[result.FiscalDays];
            for (int i = 0; i < result.FiscalDays; i++)
            {
                ordDay[i] = -1m;  // sentinel: unclaimed
                casDay[i] = -1m;
            }
            if (periods != null)
            {
                for (int p = 0; p < periods.Count; p++)
                {
                    EntitlementPeriodInput per = periods[p];
                    if (per == null) { continue; }
                    if (per.ExemptFromReduction)
                    {
                        // 6.1: Maternity/Hajj never reduce the entitlement - skip entirely
                        result.Notes.Add("\u0641\u062a\u0631\u0629 \u0645\u0639\u0641\u0627\u0629 \u0645\u0646 \u062a\u0623\u062b\u064a\u0631 \u0627\u0644\u0627\u0633\u062a\u062d\u0642\u0627\u0642: " +
                            per.StartDate.ToString("yyyy-MM-dd") + " \u2190 " + per.EndDate.ToString("yyyy-MM-dd") +
                            (string.IsNullOrEmpty(per.Reason) ? "" : " (" + per.Reason + ")"));
                        continue;
                    }
                    DateTime s = per.StartDate < fiscalStart ? fiscalStart : per.StartDate;
                    DateTime e = per.EndDate > fiscalEnd ? fiscalEnd : per.EndDate;
                    if (e < s) { continue; }
                    int idx = DaysInclusive(fiscalStart, s) - 1;
                    int len = DaysInclusive(s, e);
                    for (int i = idx; i < idx + len; i++)
                    {
                        // highest non-exempt ratio claimed wins the day (6.3);
                        // sentinel -1 lets a 0-ratio period claim its days too
                        decimal oldOrd = ordDay[i];
                        decimal oldCas = casDay[i];
                        if (ordDay[i] < 0m || per.OrdinaryRatio > oldOrd)
                        {
                            ordDay[i] = per.OrdinaryRatio;
                            oldOrd = per.OrdinaryRatio;
                        }
                        if (casDay[i] < 0m || per.CasualRatio > oldCas)
                        {
                            casDay[i] = per.CasualRatio;
                        }
                        if (reason[i] == null || per.OrdinaryRatio >= oldOrd)
                        {
                            reason[i] = per.Reason;
                            source[i] = per.DecisionSource;
                        }
                    }
                }
            }

            // uncovered days default to full-time ratio (1m)
            for (int i = 0; i < result.FiscalDays; i++)
            {
                if (ordDay[i] < 0m) { ordDay[i] = 1m; }
                if (casDay[i] < 0m) { casDay[i] = 1m; }
            }

            // build contiguous slices + accumulate
            decimal ordSum = 0m, casSum = 0m;
            int i2 = 0;
            while (i2 < result.FiscalDays)
            {
                int j = i2;
                while (j + 1 < result.FiscalDays &&
                       ordDay[j + 1] == ordDay[i2] &&
                       casDay[j + 1] == casDay[i2] &&
                       reason[j + 1] == reason[i2] &&
                       source[j + 1] == source[i2])
                {
                    j++;
                }
                EntitlementSlice slice = new EntitlementSlice();
                slice.StartDate = fiscalStart.AddDays(i2);
                slice.EndDate = fiscalStart.AddDays(j);
                slice.Days = j - i2 + 1;
                slice.OrdinaryRatio = ordDay[i2];
                slice.CasualRatio = casDay[i2];
                slice.Reason = reason[i2] ?? "\u062f\u0648\u0627\u0645 \u0643\u0627\u0645\u0644";
                slice.DecisionSource = source[i2];
                slice.OrdinaryEarned = baseOrdinaryDays * ((decimal)slice.Days / result.FiscalDays) * slice.OrdinaryRatio;
                slice.CasualEarned = baseCasualDays * ((decimal)slice.Days / result.FiscalDays) * slice.CasualRatio;
                result.Slices.Add(slice);
                ordSum += slice.OrdinaryEarned;
                casSum += slice.CasualEarned;
                i2 = j + 1;
            }
            result.OrdinaryEntitlement = ordSum;
            result.CasualEntitlement = casSum;
            if (policy != null)
            {
                result.OrdinaryRounded = Rounding.Apply(ordSum, policy.OrdinaryRounding);
                result.CasualRounded = Rounding.Apply(casSum, policy.CasualRounding);
            }
            else
            {
                result.OrdinaryRounded = ordSum;
                result.CasualRounded = casSum;
            }
            return result;
        }

        /// <summary>Inclusive day count between two dates.</summary>
        public static int DaysInclusive(DateTime start, DateTime end)
        {
            return (int)(end.Date.AddDays(1) - start.Date).TotalDays;
        }
    }
}
