using System;

namespace HR.Entities
{
    /// <summary>
    /// A stored sick-leave cycle (rule 9.3): one 360-day window that renews
    /// every N years measured from the employee's FIRST work date. Cycles are
    /// persisted so consumption accumulates across requests instead of every
    /// request starting a fresh cycle (strict rule 18).
    /// </summary>
    public class SickCycleRecord
    {
        public int CycleId { get; set; }

        public int? EmployeeId { get; set; }

        /// <summary>The employee's first work date the whole chain anchors to.</summary>
        public DateTime? FirstWorkDate { get; set; }

        public DateTime? CycleStart { get; set; }

        public DateTime? CycleEnd { get; set; }

        public int? CycleYears { get; set; }

        public DateTime? CreatedAt { get; set; }
    }

    /// <summary>One posted sick-leave consumption chunk inside a cycle, with
    /// the automatic per-slab split (rule 9.5) kept for auditing.</summary>
    public class SickConsumptionRecord
    {
        public int ConsumptionId { get; set; }

        public int? CycleId { get; set; }

        public int? LeaveId { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public decimal? Slab1Days { get; set; }

        public decimal? Slab2Days { get; set; }

        public decimal? Slab3Days { get; set; }

        public DateTime? CreatedAt { get; set; }
    }
}
