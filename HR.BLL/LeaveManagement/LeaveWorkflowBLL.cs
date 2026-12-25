using System;
using System.Collections.Generic;
using HR.BLL.LeaveEngine;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL.LeaveManagement
{
    /// <summary>
    /// The Posted workflow (master-prompt rule 13): approval is an
    /// administrative decision, posting registers the FINANCIAL/BALANCE
    /// effect in the ledger. Nothing is ever deducted at request creation or
    /// approval time (strict rule 9); deduction happens exactly once, at
    /// posting, guarded idempotently in the same transaction (rules 10/23).
    /// Cancelling a posted request writes a reverse entry - the original
    /// movement is never edited or deleted (rule 11).
    /// </summary>
    public static class LeaveWorkflowBLL
    {
        public const string StatusPending = "Pending";
        public const string StatusApproved = "Approved";
        public const string StatusRejected = "Rejected";
        public const string StatusPosted = "Posted";
        public const string StatusCancelled = "Cancelled";

        public const string EntryDeduction = "LeaveDeduction";
        public const string EntryCancellation = "LeaveCancellation";
        public const string EntryAdjustment = "LeaveAdjustment";
        public const string EntryAdminCorrection = "AdministrativeCorrection";
        public const string EntryCarryForwardIn = "CarryForwardIn";
        public const string EntryCarryForwardOut = "CarryForwardOut";
        public const string EntryPermissionDeduction = "PermissionDeduction";
        public const string EntryReturnAdjustment = "ReturnAdjustment";
        public const string EntryOpeningBalance = "OpeningBalance";

        /// <summary>
        /// Pure workflow state machine: which statuses may be posted. Unit
        /// tested (LW1) so the transition table cannot silently regress.
        /// </summary>
        public static bool CanPost(string status)
        {
            return status == StatusApproved;
        }

        /// <summary>Pure workflow state machine: which statuses may be approved
        /// or rejected. Both decisions are only reachable from Pending, so a
        /// Posted/Cancelled/Rejected request can never be re-decided. Unit
        /// tested (LW10) so the transition table cannot silently regress.</summary>
        public static bool CanApprove(string status)
        {
            return status == StatusPending;
        }

        /// <summary>Pure workflow state machine: rejection shares the guard of
        /// approval (same source state, different target).</summary>
        public static bool CanReject(string status)
        {
            return status == StatusPending;
        }

        /// <summary>Pure workflow state machine: only a POSTED request may be
        /// cancelled, and the cancellation writes a reverse ledger entry - the
        /// original deduction is never edited or deleted (rule 13.3). Unit
        /// tested (LW10).</summary>
        public static bool CanCancelPosted(string status)
        {
            return status == StatusPosted;
        }

        /// <summary>Pure helper: balance-after = balance-before + signed amount.</summary>
        public static decimal BalanceAfter(decimal? balanceBefore, decimal amount)
        {
            return (balanceBefore ?? 0m) + amount;
        }

        /// <summary>
        /// Posts an APPROVED request: recomputes the engine days, records the
        /// LeaveDeduction ledger movement, stores the policy snapshot and
        /// marks the request Posted. Idempotent: a second post of the same
        /// request throws instead of deducting twice. A posted SICK request
        /// additionally records its automatic slab split in the sick-cycle
        /// tables (documentation only - never balance arithmetic; a failure
        /// there is audited and does not undo the committed posting).
        /// </summary>
        public static void PostLeave(int leaveId)
        {
            AppContext.RequirePermission("Leave.Post");
            LeaveRequestView stored = LeaveDAL.GetRequestView(leaveId);
            if (stored == null)
            {
                throw new BusinessException("طلب الإجازة غير موجود.");
            }
            if (!CanPost(stored.Status))
            {
                if (stored.Status == StatusPosted)
                {
                    throw new BusinessException("سبق ترحيل هذا الطلب — لا يمكن الخصم مرتين (المرجع: دفتر حركات الرصيد).");
                }
                throw new BusinessException("الترحيل متاح للطلبات المعتمدة فقط — حالة الطلب الحالية: " + stored.Status + ".");
            }
            if (stored.StartDate != null)
            {
                MonthLockBLL.EnforceOpen(stored.StartDate.Value, stored.EndDate ?? stored.StartDate.Value);
            }
            else if (stored.EndDate != null)
            {
                MonthLockBLL.EnforceOpen(stored.EndDate.Value);
            }
            LeaveType type = LeaveDAL.GetTypeById(stored.LeaveTypeId ?? 0);
            if (type == null)
            {
                throw new BusinessException("نوع الإجازة غير موجود.");
            }
            decimal days = stored.DaysCount ?? 0m;
            if (days <= 0m)
            {
                throw new BusinessException("أيام الطلب غير صالحة للترحيل: " + days + ".");
            }
            // re-check the balance at posting time (the approval may be stale)
            int year = LeaveBLL.BalanceYearFor(stored.StartDate ?? DateTime.Now);
            LeaveBalance balance = LeaveBLL.GetOrInitBalance(stored.EmployeeId ?? 0, year, type.LeaveTypeId);
            decimal available = (balance.Remaining ?? 0m) +
                (LeaveBLL.IsBalanceType(type) ? LeaveBLL.UsableCarryOver(stored.EmployeeId ?? 0, year, type) : 0m);
            if (days > available)
            {
                throw new BusinessException("الرصيد لا يكفي عند الترحيل — المطلوب: " + days +
                    " يوم، المتاح: " + available + " يوم (" + type.TypeName + ").");
            }
            string userName = AppContext.CurrentUser == null ? "" : AppContext.CurrentUser.Username;
            LeavePolicy policy = new LeavePolicy();
            LeaveLedgerEntry entry = new LeaveLedgerEntry();
            entry.EmployeeId = stored.EmployeeId;
            entry.LeaveTypeId = stored.LeaveTypeId;
            entry.FiscalYear = year;
            entry.EntryKind = EntryDeduction;
            entry.Amount = -days;
            entry.BalanceBefore = available;
            entry.BalanceAfter = BalanceAfter(available, -days);
            entry.LeaveId = leaveId;
            entry.UserName = userName;
            entry.Notes = "ترحيل طلب إجازة " + type.TypeName +
                " من " + (stored.StartDate ?? DateTime.MinValue).ToString("yyyy-MM-dd") +
                " إلى " + (stored.EndDate ?? DateTime.MinValue).ToString("yyyy-MM-dd");
            int ledgerId = LeaveLedgerDAL.InsertIdempotent(entry);
            if (ledgerId < 0)
            {
                // a movement with the same (LeaveId, kind) already exists:
                // refuse to deduct twice no matter what the status column says
                throw new BusinessException("توجد حركة خصم مسجّلة سابقًا لهذا الطلب — تم إلغاء العملية (منع الخصم المزدوج).");
            }
            LeaveDAL.SetRequestPosted(leaveId, CurrentUserId(), policy.Snapshot());
            LeaveBLL.GetOrInitBalance(stored.EmployeeId ?? 0, year, type.LeaveTypeId);
            AuditBLL.Log("Leave.Post", "LeaveRequests", leaveId.ToString(),
                StatusApproved, StatusPosted + " — أيام: " + days + " — حركة رقم " + ledgerId);
            RegisterSickConsumption(type, stored, leaveId, days);
        }

        /// <summary>
        /// Records the sick-cycle slab split of a POSTED sick-leave request
        /// (identified by the LeaveTypeCode "Sick" convention, the same one
        /// the demo data and the leave screens rely on). The registration is
        /// pure documentation in SickCycles/SickConsumptions - no balance
        /// arithmetic - so a failure is written to the audit trail and the
        /// committed posting stays intact. Cancelling the posting does not
        /// delete the consumption record (rule 11: the original movement is
        /// never edited or deleted); the audit trail keeps both sides.
        /// </summary>
        private static void RegisterSickConsumption(LeaveType type, LeaveRequestView stored,
            int leaveId, decimal days)
        {
            if (type == null || (stored.EmployeeId ?? 0) <= 0 ||
                !string.Equals(type.LeaveTypeCode, "Sick", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            try
            {
                DateTime fromDate = stored.StartDate ?? DateTime.Now;
                DateTime toDate = stored.EndDate ?? fromDate;
                decimal ageYears = 0m;
                Employee employee = EmployeeDAL.GetById(stored.EmployeeId ?? 0);
                if (employee != null && employee.BirthDate != null)
                {
                    int age = fromDate.Year - employee.BirthDate.Value.Year;
                    if (fromDate.Date < employee.BirthDate.Value.Date.AddYears(age))
                    {
                        age--;
                    }
                    if (age < 0)
                    {
                        age = 0;
                    }
                    ageYears = Convert.ToDecimal(age);
                }
                SickCycleBLL.RegisterConsumption(stored.EmployeeId ?? 0, leaveId,
                    fromDate, toDate, days, ageYears);
            }
            catch (Exception ex)
            {
                AuditBLL.Log("Leave.SickConsumption.Failed", "LeaveRequests", leaveId.ToString(),
                    null, "فشل تسجيل شرائح الدورة المرضية بعد الترحيل: " + ex.Message);
            }
        }

        /// <summary>
        /// Cancels a POSTED request: writes the reverse LeaveCancellation
        /// entry, marks the request Cancelled and refreshes the balance. The
        /// original deduction row remains untouched (rule 13.3).
        /// </summary>
        public static void CancelPosted(int leaveId, string reason)
        {
            AppContext.RequirePermission("Leave.Post");
            LeaveRequestView stored = LeaveDAL.GetRequestView(leaveId);
            if (stored == null)
            {
                throw new BusinessException("طلب الإجازة غير موجود.");
            }
            if (!CanCancelPosted(stored.Status))
            {
                throw new BusinessException("الإلغاء متاح للطلبات المُرحَّلة فقط — حالة الطلب الحالية: " + stored.Status + ".");
            }
            int year = LeaveBLL.BalanceYearFor(stored.StartDate ?? DateTime.Now);
            decimal days = stored.DaysCount ?? 0m;
            string userName = AppContext.CurrentUser == null ? "" : AppContext.CurrentUser.Username;
            LeaveLedgerEntry reverse = new LeaveLedgerEntry();
            reverse.EmployeeId = stored.EmployeeId;
            reverse.LeaveTypeId = stored.LeaveTypeId;
            reverse.FiscalYear = year;
            reverse.EntryKind = EntryCancellation;
            reverse.Amount = days;
            reverse.BalanceBefore = null;
            reverse.BalanceAfter = null;
            reverse.LeaveId = leaveId;
            reverse.UserName = userName;
            reverse.Notes = "إلغاء ترحيل طلب إجازة" +
                (string.IsNullOrEmpty(reason) ? "" : " — السبب: " + reason) +
                " (حركة عكسية — الحركة الأصلية محفوظة)";
            int ledgerId = LeaveLedgerDAL.InsertIdempotent(reverse);
            if (ledgerId < 0)
            {
                throw new BusinessException("هذا الطلب سبق إلغاؤه — توجد حركة عكسية مسجّلة.");
            }
            LeaveDAL.SetRequestCancelled(leaveId, CurrentUserId());
            LeaveBLL.GetOrInitBalance(stored.EmployeeId ?? 0, year, stored.LeaveTypeId ?? 0);
            AuditBLL.Log("Leave.CancelPosted", "LeaveRequests", leaveId.ToString(),
                StatusPosted, StatusCancelled + " — أيام مُعادة: " + days +
                (string.IsNullOrEmpty(reason) ? "" : " — السبب: " + reason));
            ReverseSickConsumption(stored, leaveId);
        }

        /// <summary>
        /// Owner-approved: cancelling the POST of a sick leave also reverses
        /// the consumption chunks registered at posting time (the sick-cycle
        /// tables are documentation of the live cycle, while the leave ledger
        /// keeps its untouched reverse movement per rule 11). A failure here
        /// can never undo the already-committed cancellation - it is written
        /// as an isolated audit entry instead.
        /// </summary>
        private static void ReverseSickConsumption(LeaveRequestView stored, int leaveId)
        {
            try
            {
                if ((stored.LeaveTypeId ?? 0) <= 0)
                {
                    return;
                }
                LeaveType type = LeaveDAL.GetTypeById(stored.LeaveTypeId ?? 0);
                if (type == null ||
                    !string.Equals(type.LeaveTypeCode, "Sick", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                SickCycleBLL.ReverseConsumption(leaveId);
            }
            catch (Exception ex)
            {
                AuditBLL.Log("Leave.SickConsumption.Reverse.Failed", "LeaveRequests",
                    leaveId.ToString(), null,
                    "فشل عكس سجل الاستهلاك عند إلغاء الترحيل: " + ex.Message);
            }
        }

        /// <summary>
        /// Documents a manual balance adjustment (increase or decrease) with
        /// its own ledger kind, the responsible user and the reason (rules
        /// 5.2/5.4). Requires the dedicated "Leaves.Adjust" permission.
        /// </summary>
        public static void AdjustBalance(int employeeId, int year, int leaveTypeId,
            decimal amount, string reason, bool administrative)
        {
            AppContext.RequirePermission("Leaves.Adjust");
            if (amount == 0m)
            {
                throw new BusinessException("قيمة التسوية يجب أن تكون غير صفرية.");
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new BusinessException("سبب التسوية مطلوب لتوثيق الحركة.");
            }
            LeaveType type = LeaveDAL.GetTypeById(leaveTypeId);
            if (type == null)
            {
                throw new BusinessException("نوع الإجازة غير موجود.");
            }
            LeaveBalance balance = LeaveBLL.GetOrInitBalance(employeeId, year, leaveTypeId);
            string userName = AppContext.CurrentUser == null ? "" : AppContext.CurrentUser.Username;
            LeaveLedgerEntry entry = new LeaveLedgerEntry();
            entry.EmployeeId = employeeId;
            entry.LeaveTypeId = leaveTypeId;
            entry.FiscalYear = year;
            entry.EntryKind = administrative ? EntryAdminCorrection : EntryAdjustment;
            entry.Amount = amount;
            entry.BalanceBefore = balance.Remaining ?? 0m;
            entry.BalanceAfter = BalanceAfter(balance.Remaining ?? 0m, amount);
            entry.LeaveId = null;
            entry.UserName = userName;
            entry.Notes = (administrative ? "تسوية إدارية: " : "تسوية رصيد: ") + reason;
            int ledgerId = LeaveLedgerDAL.InsertIdempotent(entry);
            if (ledgerId < 0)
            {
                throw new BusinessException("حركة مطابقة مسجّلة سابقًا — راجع دفتر الحركات.");
            }
            AuditBLL.Log("Leave.AdjustBalance", "LeaveBalances",
                employeeId + "/" + year + "/" + leaveTypeId,
                (balance.Remaining ?? 0m).ToString(System.Globalization.CultureInfo.InvariantCulture),
                entry.BalanceAfter.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + " — " + entry.Notes);
        }

        /// <summary>Ledger movements for the on-screen statement (report 3 of rule 21).</summary>
        public static List<LeaveLedgerEntry> Entries(int? employeeId, int? leaveTypeId, int? fiscalYear)
        {
            AppContext.RequireAnyPermission(new string[] { "Leave.Post", "Leaves.Adjust", "Leaves.Approve", "Leaves.Balances" });
            return LeaveLedgerDAL.List(employeeId, leaveTypeId, fiscalYear, 1000);
        }

        private static int CurrentUserId()
        {
            return AppContext.CurrentUser == null ? 0 : AppContext.CurrentUser.UserId;
        }
    }
}
