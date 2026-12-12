using System;

namespace HR.Entities
{
    /// <summary>
    /// One part-time employment period (rule 11): the work-percentage, the
    /// salary percentage and the two entitlement ratios are stored per period
    /// and deliberately separated - the 65% default lives in the policy, never
    /// hardcoded (rule 11.1).
    /// </summary>
    public class PartTimePeriod
    {
        public int PeriodId { get; set; }

        public int? EmployeeId { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public decimal? WorkRatio { get; set; }

        public decimal? SalaryRatio { get; set; }

        /// <summary>Ordinary-leave entitlement ratio for this period (0..1).</summary>
        public decimal? OrdinaryRatio { get; set; }

        /// <summary>Casual-leave entitlement ratio for this period (0..1).</summary>
        public decimal? CasualRatio { get; set; }

        public string DecisionNo { get; set; }

        public string Notes { get; set; }

        public int? CreatedBy { get; set; }

        public DateTime? CreatedAt { get; set; }
    }
}
