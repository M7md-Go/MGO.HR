using System;
using System.Collections.Generic;

namespace HR.BLL.LeaveEngine
{
    /// <summary>One slab split of a sick-leave request (prompt 9.4/9.5).</summary>
    public class SickSlabSplit
    {
        public int SlabIndex;        // 1, 2, 3
        public int Days;
        public decimal PayPct;       // 0-100
        public decimal StartOffsetDays; // offset inside the cycle where this split starts
    }

    /// <summary>Result of a sick-leave cycle consumption check.</summary>
    public class SickCycleResult
    {
        public bool Allowed = true;
        public string RejectReason;
        public DateTime CycleStart;
        public DateTime CycleEnd;
        public int CycleDays;
        public int PriorConsumedDays;    // already consumed in the CURRENT cycle
        public int RequestedDays;
        public int RemainingDays;        // in the current cycle, BEFORE this request
        public int RemainingDaysAfter;   // in the current cycle, AFTER this request
        public decimal AgeAtConsumption;
        public List<SickSlabSplit> Splits = new List<SickSlabSplit>();
        public List<string> Notes = new List<string>();
        public string PolicySnapshot;
    }

    /// <summary>
    /// Sick-leave cycle calculator - prompt section 9. The cycle is 360 days
    /// (configurable) renewing every SickCycleYears years from the FIRST WORK
    /// DATE (9.3) - a new cycle never starts per-request. Slabs (9.4):
    ///   1: first 90 days at 100%
    ///   2: next 90 days at 75%
    ///   3: remaining 180 days at 50% (age under the limit) or 75% (50+)
    /// A single request crossing slab boundaries is split automatically (9.5).
    /// Pure function: no database, no request entity.
    /// </summary>
    public static class SickCycleCalculator
    {
        /// <summary>
        /// firstWorkDate: first employment date (cycle origin). consumptionDate:
        /// the start date of the sick request being evaluated. priorConsumedDays:
        /// total sick days already consumed in the CURRENT cycle. ageYears: age
        /// at the consumption date. requestedDays: days of the new request.
        /// </summary>
        public static SickCycleResult Calculate(
            DateTime firstWorkDate, DateTime consumptionDate,
            int priorConsumedDays, decimal ageYears, int requestedDays, LeavePolicy policy)
        {
            SickCycleResult result = new SickCycleResult();
            int cycleDays = policy != null ? policy.SickCycleDays : 360;
            int cycleYears = policy != null ? policy.SickCycleYears : 3;
            int s1 = policy != null ? policy.SickSlab1Days : 90;
            int s2 = policy != null ? policy.SickSlab2Days : 90;
            decimal p1 = policy != null ? policy.SickSlab1PayPct : 100m;
            decimal p2 = policy != null ? policy.SickSlab2PayPct : 75m;
            decimal p3Under = policy != null ? policy.SickSlab3PayPctUnderFifty : 50m;
            decimal p3Fifty = policy != null ? policy.SickSlab3PayPctFiftyPlus : 75m;
            int ageLimit = policy != null ? policy.SickAgeLimitYears : 50;
            result.PolicySnapshot = policy == null ? "" : policy.Snapshot();
            result.CycleDays = cycleDays;
            result.PriorConsumedDays = priorConsumedDays;
            result.RequestedDays = requestedDays;
            result.AgeAtConsumption = ageYears;

            if (requestedDays <= 0)
            {
                result.Allowed = false;
                result.RejectReason = "\u0644\u0627 \u062a\u0648\u062c\u062f \u0623\u064a\u0627\u0645 \u0641\u064a \u0627\u0644\u0637\u0644\u0628 \u0627\u0644\u0645\u0631\u0636\u064a.";
                return result;
            }

            // current cycle window (renews every cycleYears years from first work date)
            DateTime cycleStart = firstWorkDate;
            while (true)
            {
                DateTime next = cycleStart.AddYears(cycleYears);
                if (consumptionDate >= next)
                {
                    cycleStart = next;
                }
                else
                {
                    break;
                }
            }
            DateTime cycleEnd = cycleStart.AddYears(cycleYears).AddDays(-1);
            result.CycleStart = cycleStart;
            result.CycleEnd = cycleEnd;

            result.RemainingDays = cycleDays - priorConsumedDays;
            if (priorConsumedDays < 0) { priorConsumedDays = 0; }
            if (priorConsumedDays >= cycleDays)
            {
                result.Allowed = false;
                result.RemainingDays = 0;
                result.RemainingDaysAfter = 0;
                result.RejectReason = "\u0627\u0633\u062a\u064f\u0647\u0644\u0643\u062a \u062f\u0648\u0631\u0629 \u0627\u0644\u0625\u062c\u0627\u0632\u0627\u062a \u0627\u0644\u0645\u0631\u0636\u064a\u0629 \u0628\u0627\u0644\u0643\u0627\u0645\u0644 (" + cycleDays +
                    " \u064a\u0648\u0645\u064b\u0627) \u2014 \u0627\u0644\u062f\u0648\u0631\u0629 \u0627\u0644\u062d\u0627\u0644\u064a\u0629: " + cycleStart.ToString("yyyy-MM-dd") +
                    " \u0625\u0644\u0649 " + cycleEnd.ToString("yyyy-MM-dd") + ".";
                return result;
            }
            if (requestedDays > result.RemainingDays)
            {
                result.Allowed = false;
                result.RemainingDaysAfter = 0;
                result.RejectReason = "\u0627\u0644\u0623\u064a\u0627\u0645 \u0627\u0644\u0645\u0637\u0644\u0648\u0628\u0629 (" + requestedDays +
                    ") \u062a\u062a\u062c\u0627\u0648\u0632 \u0627\u0644\u0645\u062a\u0628\u0642\u064a \u0645\u0646 \u062f\u0648\u0631\u0629 \u0627\u0644\u0645\u0631\u0636\u064a\u0629 (" + result.RemainingDays +
                    " \u064a\u0648\u0645 \u0645\u0646 \u0623\u0635\u0644 " + cycleDays + " \u064a\u0648\u0645\u064b\u0627).";
                return result;
            }

            // slab 3 pay depends on the age at the consumption date (9.4)
            decimal slab3Pct = ageYears >= ageLimit ? p3Fifty : p3Under;
            result.RemainingDaysAfter = result.RemainingDays - requestedDays;

            // split the consumption across the slabs starting at priorConsumedDays (9.5)
            int consumeFrom = priorConsumedDays;
            int consumeTo = priorConsumedDays + requestedDays - 1; // inclusive offsets
            AddSplit(result, 1, consumeFrom, consumeTo, 0, s1, p1);
            AddSplit(result, 2, consumeFrom, consumeTo, s1, s1 + s2, p2);
            AddSplit(result, 3, consumeFrom, consumeTo, s1 + s2, cycleDays, slab3Pct);
            return result;
        }

        private static void AddSplit(SickCycleResult result, int slabIndex,
            int from, int to, int slabStart, int slabEnd, decimal payPct)
        {
            int lo = from > slabStart ? from : slabStart;
            int hi = to < slabEnd - 1 ? to : slabEnd - 1;
            if (hi < lo) { return; }
            SickSlabSplit split = new SickSlabSplit();
            split.SlabIndex = slabIndex;
            split.Days = hi - lo + 1;
            split.PayPct = payPct;
            split.StartOffsetDays = lo;
            result.Splits.Add(split);
        }

        /// <summary>Resolves the cycle window only (used by screens to display it).</summary>
        public static void ResolveCycle(DateTime firstWorkDate, DateTime consumptionDate,
            int cycleYears, out DateTime cycleStart, out DateTime cycleEnd)
        {
            cycleStart = firstWorkDate;
            while (consumptionDate >= cycleStart.AddYears(cycleYears))
            {
                cycleStart = cycleStart.AddYears(cycleYears);
            }
            cycleEnd = cycleStart.AddYears(cycleYears).AddDays(-1);
        }
    }
}
