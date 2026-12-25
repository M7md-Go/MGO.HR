using System;
using System.Collections.Generic;
using System.Globalization;
using HR.BLL.LeaveEngine;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL.LeaveManagement
{
    /// <summary>
    /// Hourly permission service (rule 12): 1-2h bounds, a monthly count cap
    /// enforced inside the insert transaction, and the Mode A / Mode B
    /// deduction computed by PermissionCalculator AT APPROVAL TIME. The mode
    /// used is stored with every permission so a later mode change never
    /// re-interprets history (strict rule 20). Deducted hours land in the
    /// balance ledger as PermissionDeduction movements.
    /// </summary>
    public static class LeavePermissionBLL
    {
        public const string StatusPending = "Pending";
        public const string StatusApproved = "Approved";
        public const string StatusRejected = "Rejected";

        public static List<LeavePermission> List(int? employeeId, DateTime? from, DateTime? to)
        {
            AppContext.RequireAnyPermission(new string[] { "Leaves.Permissions", "Leaves.Approve" });
            return LeavePermissionDAL.List(employeeId, from, to, 1000);
        }

        public static int Add(LeavePermission permission)
        {
            AppContext.RequireAnyPermission(new string[] { "Leaves.Permissions", "Leaves.Approve" });
            LeavePolicy policy = new LeavePolicy();
            ValidateBounds(permission, policy);
            permission.Status = StatusPending;
            permission.DeductMode = policy.PermissionModeA ? "A" : "B";
            permission.DeductedDays = 0m;
            permission.CreatedBy = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            int permissionId = LeavePermissionDAL.Insert(permission, policy.PermissionMaxPerMonth);
            AuditBLL.Log("Leave.PermissionAdd", "LeavePermissions", permissionId.ToString(), null,
                "الموظف=" + permission.EmployeeId +
                "، التاريخ=" + (permission.PermissionDate ?? DateTime.MinValue).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                "، الساعات=" + (permission.Hours ?? 0m).ToString(CultureInfo.InvariantCulture) +
                "، النمط=" + permission.DeductMode);
            return permissionId;
        }

        public static void Approve(int permissionId)
        {
            AppContext.RequirePermission("Leaves.Permissions");
            LeavePermission permission = LeavePermissionDAL.GetById(permissionId);
            if (permission == null)
            {
                throw new BusinessException("الإذن غير موجود.");
            }
            if (permission.Status != StatusPending)
            {
                throw new BusinessException("الاعتماد متاح للأذونات المعلّقة فقط — الحالة الحالية: " + permission.Status + ".");
            }
            LeavePolicy policy = new LeavePolicy();
            // prior pool: approved permissions of the SAME month registered
            // before this one (the pool accumulates per rule 12.2 Mode B)
            DateTime monthStart = new DateTime(permission.PermissionDate.Value.Year, permission.PermissionDate.Value.Month, 1);
            List<LeavePermission> monthRows = LeavePermissionDAL.ListByMonth(permission.EmployeeId ?? 0,
                monthStart.Year, monthStart.Month);
            decimal priorHours = 0m;
            int priorCount = 0;
            for (int i = 0; i < monthRows.Count; i++)
            {
                LeavePermission other = monthRows[i];
                if (other.PermissionId == permissionId || other.Status != StatusApproved)
                {
                    continue;
                }
                priorHours += other.Hours ?? 0m;
                if ((other.PermissionDate ?? DateTime.MinValue) < (permission.PermissionDate ?? DateTime.MinValue))
                {
                    priorCount++;
                }
            }
            // the exceed-with-privilege policy branch (rule 12.3): only when
            // the policy allows it AND the caller holds the dedicated privilege
            bool allowExceed = policy.PermissionAllowExceedWithPrivilege &&
                AppContext.HasPermission("Leaves.PermissionsExceed");
            PermissionResult result = PermissionCalculator.Calculate(
                permission.Hours ?? 0m, priorCount, priorHours, policy, allowExceed);
            if (!result.Allowed)
            {
                throw new BusinessException(result.RejectReason);
            }
            decimal deducted = result.DeductOrdinaryDays;
            LeavePermissionDAL.SetStatus(permissionId, StatusApproved, CurrentUserId(), deducted);
            if (deducted > 0m)
            {
                int annualTypeId = AnnualLeaveTypeId();
                if (annualTypeId > 0)
                {
                    int year = LeaveBLL.BalanceYearFor(permission.PermissionDate ?? DateTime.Now);
                    // Owner rule (2026-12-19): same no-auto-balance gate as leave entry —
                    // a deduction from a quota-managed type is refused unless the balance
                    // was explicitly entered (otherwise the ledger would move against an
                    // assumed quota).
                    LeaveBLL.RequireEnteredBalance(permission.EmployeeId ?? 0, year, annualTypeId);
                    LeaveBalance balance = LeaveBLL.GetOrInitBalance(permission.EmployeeId ?? 0, year, annualTypeId);
                    LeaveLedgerEntry entry = new LeaveLedgerEntry();
                    entry.EmployeeId = permission.EmployeeId;
                    entry.LeaveTypeId = annualTypeId;
                    entry.FiscalYear = year;
                    entry.EntryKind = LeaveWorkflowBLL.EntryPermissionDeduction;
                    entry.Amount = -deducted;
                    entry.BalanceBefore = balance.Remaining ?? 0m;
                    entry.BalanceAfter = LeaveWorkflowBLL.BalanceAfter(balance.Remaining ?? 0m, -deducted);
                    entry.LeaveId = null;
                    entry.PermissionId = permissionId;
                    entry.UserName = AppContext.CurrentUser == null ? "" : AppContext.CurrentUser.Username;
                    entry.Notes = "خصم إذن بالساعات (" + (permission.Hours ?? 0m).ToString(CultureInfo.InvariantCulture) +
                        " ساعة — نمط " + permission.DeductMode + ")";
                    int ledgerId = LeaveLedgerDAL.InsertIdempotent(entry);
                    if (ledgerId < 0)
                    {
                        throw new BusinessException("حركة خصم مطابقة مسجّلة سابقًا لهذا الإذن — منع الخصم المزدوج.");
                    }
                    LeaveBLL.GetOrInitBalance(permission.EmployeeId ?? 0, year, annualTypeId);
                }
            }
            AuditBLL.Log("Leave.PermissionApprove", "LeavePermissions", permissionId.ToString(),
                StatusPending, StatusApproved + " — أيام مخصومة: " + deducted.ToString(CultureInfo.InvariantCulture) +
                " — النمط: " + permission.DeductMode);
        }

        public static void Reject(int permissionId)
        {
            AppContext.RequirePermission("Leaves.Permissions");
            LeavePermission permission = LeavePermissionDAL.GetById(permissionId);
            if (permission == null)
            {
                throw new BusinessException("الإذن غير موجود.");
            }
            if (permission.Status != StatusPending)
            {
                throw new BusinessException("الرفض متاح للأذونات المعلّقة فقط.");
            }
            LeavePermissionDAL.SetStatus(permissionId, StatusRejected, CurrentUserId(), 0m);
            AuditBLL.Log("Leave.PermissionReject", "LeavePermissions", permissionId.ToString(),
                StatusPending, StatusRejected);
        }

        /// <summary>Pure validation of the 1-2h bounds (unit-tested, LW7).</summary>
        public static void ValidateBounds(LeavePermission permission, LeavePolicy policy)
        {
            if (permission == null || permission.EmployeeId == null || permission.EmployeeId.Value <= 0)
            {
                throw new BusinessException("الموظف مطلوب للإذن.");
            }
            if (permission.PermissionDate == null)
            {
                throw new BusinessException("تاريخ الإذن مطلوب.");
            }
            decimal hours = permission.Hours ?? 0m;
            if (hours < policy.PermissionMinHours || hours > policy.PermissionMaxHours)
            {
                throw new BusinessException("مدة الإذن يجب أن تكون بين " +
                    policy.PermissionMinHours.ToString(CultureInfo.InvariantCulture) + " و" +
                    policy.PermissionMaxHours.ToString(CultureInfo.InvariantCulture) + " ساعة.");
            }
        }

        /// <summary>Resolves the Annual leave-type id the permission deduction draws from.</summary>
        private static int AnnualLeaveTypeId()
        {
            foreach (LeaveType type in LeaveDAL.GetTypes())
            {
                if (string.Equals(type.LeaveTypeCode, "Annual", StringComparison.OrdinalIgnoreCase))
                {
                    return type.LeaveTypeId;
                }
            }
            return 0;
        }

        private static int CurrentUserId()
        {
            return AppContext.CurrentUser == null ? 0 : AppContext.CurrentUser.UserId;
        }
    }
}
