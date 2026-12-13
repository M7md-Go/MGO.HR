using System;

namespace HR.Entities
{
    /// <summary>
    /// One movement in the leave balance ledger (master-prompt rule 5.4):
    /// every balance change is an append-only row with the balance before and
    /// after the movement, the responsible user and the request reference.
    /// Historical rows are never edited or deleted - corrections are reverse
    /// entries.
    /// </summary>
    public class LeaveLedgerEntry
    {
        public int LedgerId { get; set; }

        public int? EmployeeId { get; set; }

        public int? LeaveTypeId { get; set; }

        /// <summary>Fiscal-year label the movement belongs to (1/7 - 30/6 year).</summary>
        public int? FiscalYear { get; set; }

        /// <summary>One of the LeaveLedgerBLL EntryKind constants.</summary>
        public string EntryKind { get; set; }

        /// <summary>Signed amount in days: negative = consumption, positive = refund/opening.</summary>
        public decimal? Amount { get; set; }

        public decimal? BalanceBefore { get; set; }

        public decimal? BalanceAfter { get; set; }

        /// <summary>Reference to the leave request that caused the movement (nullable).</summary>
        public int? LeaveId { get; set; }

        /// <summary>Reference to the hourly permission that caused the movement (nullable).</summary>
        public int? PermissionId { get; set; }

        public string UserName { get; set; }

        public string Notes { get; set; }

        public DateTime? CreatedAt { get; set; }
    }
}
