using System;
using System.Collections.Generic;
using System.Globalization;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL.LeaveManagement
{
    /// <summary>
    /// Early return / cut-short service (rule 15): registering a return does
    /// NOT refund anything; only the APPROVED return creates the
    /// ReturnAdjustment ledger entry restoring the unused days. The original
    /// leave row is never modified - its DaysCount stays the posted amount and
    /// the refund is a documented movement (strict rule 19).
    /// </summary>
    public static class EarlyReturnBLL
    {
        /// <summary>Pure math helper (unit-tested, LW8): the refunded days for
        /// an approved return = posted days - used days (start → day before
        /// the actual return, inclusive), never negative.</summary>
        public static decimal RefundedDays(DateTime startDate, DateTime actualReturnDate, decimal postedDays)
        {
            if (actualReturnDate <= startDate)
            {
                return 0m; // same-day return keeps the full posted deduction
            }
            decimal usedDays = (decimal)(actualReturnDate.Date - startDate.Date).TotalDays;
            decimal refund = postedDays - usedDays;
            return refund > 0m ? refund : 0m;
        }

        public static List<LeaveEarlyReturn> ListByLeave(int leaveId)
        {
            return LeaveEarlyReturnDAL.ListByLeave(leaveId);
        }

        public static List<LeaveEarlyReturn> List(DateTime? from, DateTime? to)
        {
            AppContext.RequireAnyPermission(new string[] { "Leaves.EarlyReturn", "Leaves.Approve" });
            return LeaveEarlyReturnDAL.List(from, to, 1000);
        }

        /// <summary>Registers a return request WITHOUT any balance effect.</summary>
        public static int Register(int leaveId, DateTime actualReturnDate, string reason, string notes)
        {
            AppContext.RequirePermission("Leaves.EarlyReturn");
            LeaveRequestView stored = LeaveDAL.GetRequestView(leaveId);
            if (stored == null)
            {
                throw new BusinessException("طلب الإجازة غير موجود.");
            }
            if (stored.Status != LeaveWorkflowBLL.StatusPosted)
            {
                throw new BusinessException("العودة المبكرة متاحة للطلبات المُرحَّلة فقط — الحالة الحالية: " + stored.Status + ".");
            }
            if (stored.StartDate == null || actualReturnDate < stored.StartDate.Value)
            {
                throw new BusinessException("تاريخ العودة الفعلي يجب أن يكون داخل فترة الإجازة.");
            }
            if (stored.EndDate != null && actualReturnDate > stored.EndDate.Value)
            {
                throw new BusinessException("تاريخ العودة الفعلي بعد نهاية الإجازة — استخدم شاشة الإجازات للمراجعة.");
            }
            LeaveEarlyReturn record = new LeaveEarlyReturn();
            record.LeaveId = leaveId;
            record.ActualReturnDate = actualReturnDate.Date;
            record.ExpectedEndDate = stored.EndDate;
            record.Reason = reason;
            record.RequestedBy = CurrentUserId();
            record.ApprovedBy = null;
            record.RefundedDays = 0m;
            record.Notes = notes;
            int returnId = LeaveEarlyReturnDAL.Insert(record);
            if (returnId < 0)
            {
                throw new BusinessException("عودة بنفس التاريخ مسجّلة سابقًا لهذا الطلب.");
            }
            AuditBLL.Log("Leave.EarlyReturnRegister", "LeaveEarlyReturns", returnId.ToString(),
                null, "الطلب=" + leaveId + "، العودة=" + actualReturnDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            return returnId;
        }

        /// <summary>Approves the return: computes the used days from the engine
        /// window and refunds the remainder through the ledger.</summary>
        public static void Approve(int returnId)
        {
            AppContext.RequirePermission("Leaves.EarlyReturn");
            List<LeaveEarlyReturn> all = LeaveEarlyReturnDAL.List(null, null, 5000);
            LeaveEarlyReturn record = all.Find(delegate(LeaveEarlyReturn r) { return r.ReturnId == returnId; });
            if (record == null)
            {
                throw new BusinessException("سجل العودة غير موجود.");
            }
            if (record.ApprovedBy != null)
            {
                throw new BusinessException("سبق اعتماد هذه العودة — لا تكرار للتسوية.");
            }
            LeaveRequestView stored = LeaveDAL.GetRequestView(record.LeaveId ?? 0);
            if (stored == null || stored.Status != LeaveWorkflowBLL.StatusPosted)
            {
                throw new BusinessException("الطلب الأصلي غير مُرحَّل أو غير موجود.");
            }
            LeaveType type = LeaveDAL.GetTypeById(stored.LeaveTypeId ?? 0);
            decimal postedDays = stored.DaysCount ?? 0m;
            decimal refund = RefundedDays(stored.StartDate ?? DateTime.MinValue,
                record.ActualReturnDate ?? DateTime.MinValue, postedDays);
            int year = LeaveBLL.BalanceYearFor(stored.StartDate ?? DateTime.Now);
            if (refund > 0m && type != null)
            {
                LeaveBalance balance = LeaveBLL.GetOrInitBalance(stored.EmployeeId ?? 0, year, type.LeaveTypeId);
                LeaveLedgerEntry entry = new LeaveLedgerEntry();
                entry.EmployeeId = stored.EmployeeId;
                entry.LeaveTypeId = stored.LeaveTypeId;
                entry.FiscalYear = year;
                entry.EntryKind = LeaveWorkflowBLL.EntryReturnAdjustment;
                entry.Amount = refund;
                entry.BalanceBefore = balance.Remaining ?? 0m;
                entry.BalanceAfter = LeaveWorkflowBLL.BalanceAfter(balance.Remaining ?? 0m, refund);
                entry.LeaveId = stored.LeaveId;
                entry.UserName = AppContext.CurrentUser == null ? "" : AppContext.CurrentUser.Username;
                entry.Notes = "عودة مبكرة معتمدة — استُخدم " + (postedDays - refund).ToString(CultureInfo.InvariantCulture) +
                    " يومًا من أصل " + postedDays.ToString(CultureInfo.InvariantCulture) + " يومًا";
                int ledgerId = LeaveLedgerDAL.InsertIdempotent(entry);
                if (ledgerId < 0)
                {
                    throw new BusinessException("حركة عودة مطابقة مسجّلة سابقًا — منع الخصم المزدوج.");
                }
                LeaveBLL.GetOrInitBalance(stored.EmployeeId ?? 0, year, type.LeaveTypeId);
            }
            LeaveEarlyReturnDAL.MarkApproved(returnId, CurrentUserId(), refund);
            AuditBLL.Log("Leave.EarlyReturnApprove", "LeaveEarlyReturns", returnId.ToString(),
                null, "الطلب=" + stored.LeaveId + "، المُعاد للرصيد=" + refund.ToString(CultureInfo.InvariantCulture) + " يومًا");
        }

        private static int CurrentUserId()
        {
            return AppContext.CurrentUser == null ? 0 : AppContext.CurrentUser.UserId;
        }
    }
}
