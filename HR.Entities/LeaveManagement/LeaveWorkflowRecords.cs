using System;

namespace HR.Entities
{
    /// <summary>An hourly exit/late permission (rule 12). Hours and the
    /// deduction mode used AT REGISTRATION TIME are persisted so a later
    /// policy-mode change never re-interprets history (strict rule 20).</summary>
    public class LeavePermission
    {
        public int PermissionId { get; set; }

        public int? EmployeeId { get; set; }

        /// <summary>Display name filled by the list query (LEFT JOIN Employees).</summary>
        public string EmployeeName { get; set; }

        public DateTime? PermissionDate { get; set; }

        /// <summary>Duration in hours (1-2 by policy).</summary>
        public decimal? Hours { get; set; }

        public string Reason { get; set; }

        /// <summary>Pending / Approved / Rejected.</summary>
        public string Status { get; set; }

        public int? ApprovedBy { get; set; }

        /// <summary>Deduction mode active when registered: "A" or "B".</summary>
        public string DeductMode { get; set; }

        /// <summary>Days actually deducted from the ordinary balance at approval time.</summary>
        public decimal? DeductedDays { get; set; }

        public int? CreatedBy { get; set; }

        public DateTime? CreatedAt { get; set; }
    }

    /// <summary>An approved early return / leave cut-short (rule 15). The
    /// original leave row is never modified - the refund is a ledger entry.</summary>
    public class LeaveEarlyReturn
    {
        public int ReturnId { get; set; }

        public int? LeaveId { get; set; }

        public DateTime? ActualReturnDate { get; set; }

        /// <summary>Expected end date captured at registration for the audit trail.</summary>
        public DateTime? ExpectedEndDate { get; set; }

        public string Reason { get; set; }

        public int? RequestedBy { get; set; }

        public int? ApprovedBy { get; set; }

        /// <summary>Days refunded to the balance when approved.</summary>
        public decimal? RefundedDays { get; set; }

        public string Notes { get; set; }

        public DateTime? CreatedAt { get; set; }
    }

    /// <summary>A stored policy version (rule 22.1): every request keeps the
    /// policy snapshot used at calculation time; versions let administrators
    /// reproduce past decisions without re-applying policy retroactively.</summary>
    public class LeavePolicyVersionRecord
    {
        public int VersionId { get; set; }

        public string VersionCode { get; set; }

        public DateTime? EffectiveFrom { get; set; }

        public string PolicyText { get; set; }

        public int? CreatedBy { get; set; }

        public DateTime? CreatedAt { get; set; }

        public string Notes { get; set; }
    }
}
