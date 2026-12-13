using System;
using System.Collections.Generic;
using HR.BLL.LeaveEngine;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL.LeaveManagement
{
    /// <summary>One preview/execution row of the carry-forward run (rule 5.5).</summary>
    public class CarryForwardRow
    {
        public int EmployeeId;
        public string EmployeeName;
        public int LeaveTypeId;
        public string TypeName;
        public decimal RemainingDays;
        public decimal CarriedDays;
        public decimal ExpiredDays;
        public bool AlreadyCarried;
        public string Note;
    }

    /// <summary>
    /// Carry-forward execution (master-prompt rule 5.5): moves the leftover
    /// balance of the PREVIOUS fiscal year into the target year through the
    /// engine's CarryForwardCalculator (all rules policy-driven - allowed
    /// switch, per-type cap, expiry, never a constant in code) and records
    /// the pair CarryForwardOut/CarryForwardIn in the balance ledger
    /// atomically and idempotently (rules 10/11/23 - a repeated run moves
    /// nothing twice and no historical row is ever deleted).
    /// Settings: "Leave.AllowCarryOver" (global switch, reused - one
    /// definition only), "Leave.CarryForward.&lt;Code&gt;.MaxDays" per balance
    /// type (-1 = uncapped, 0 = nothing carried, &gt;0 = cap),
    /// "Leave.CarryForward.ExpiryDays" (0 = no expiry, informational note).
    /// </summary>
    public static class CarryForwardBLL
    {
        public const string MaxDaysKeyPrefix = "Leave.CarryForward.";
        public const string MaxDaysKeySuffix = ".MaxDays";
        public const string ExpiryDaysKey = "Leave.CarryForward.ExpiryDays";

        /// <summary>Pure cap math (unit-tested): negative remaining carries
        /// nothing; a negative cap means uncapped; otherwise the smaller of
        /// remaining and cap.</summary>
        public static decimal ApplyCap(decimal remainingDays, decimal maxDays)
        {
            if (remainingDays <= 0m)
            {
                return 0m;
            }
            if (maxDays < 0m)
            {
                return remainingDays;
            }
            return remainingDays > maxDays ? maxDays : remainingDays;
        }

        public static string MaxDaysKey(string typeCode)
        {
            return MaxDaysKeyPrefix + (typeCode ?? string.Empty) + MaxDaysKeySuffix;
        }

        /// <summary>Configured cap for one balance type (default -1 = uncapped,
        /// matching the historical carry-over pool behavior).</summary>
        public static decimal MaxDaysFor(string typeCode)
        {
            return SettingsBLL.GetInt(MaxDaysKey(typeCode), -1);
        }

        /// <summary>Per-type cap writable by the management screen - the same
        /// "Leaves.Adjust" permission as the run itself (via
        /// SettingsBLL.SaveLeaveBalance), so configuring the cap never needs
        /// the unrelated Settings.Manage key.</summary>
        public static void SaveMaxDays(string typeCode, decimal maxDays)
        {
            SettingsBLL.SaveLeaveBalance(MaxDaysKey(typeCode),
                maxDays.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Builds the preview for the target balance year: what each
        /// employee/type would carry from targetYear-1. No writes, no
        /// permission needed (the caller's screen gates the RUN, not the look).</summary>
        public static List<CarryForwardRow> Preview(int targetYear)
        {
            List<CarryForwardRow> result = new List<CarryForwardRow>();
            bool allowed = SettingsBLL.GetBool(LeaveBLL.CarryOverKey, true);
            int expiryDays = SettingsBLL.GetInt(ExpiryDaysKey, 0);
            Dictionary<int, string> names = new Dictionary<int, string>();
            foreach (LeaveType type in LeaveDAL.GetTypes())
            {
                if (!LeaveBLL.IsBalanceType(type))
                {
                    continue;
                }
                decimal cap = MaxDaysFor(type.LeaveTypeCode);
                List<LeaveBalance> rows = LeaveDAL.ListBalancesForYear(targetYear - 1,
                    type.LeaveTypeId);
                foreach (LeaveBalance row in rows)
                {
                    if (row == null || row.EmployeeId == null)
                    {
                        continue;
                    }
                    decimal remaining = row.Remaining ?? 0m;
                    if (remaining <= 0m)
                    {
                        continue;
                    }
                    CarryForwardRow view = new CarryForwardRow();
                    view.EmployeeId = row.EmployeeId.Value;
                    view.LeaveTypeId = type.LeaveTypeId;
                    view.TypeName = type.TypeName;
                    view.RemainingDays = remaining;
                    view.CarriedDays = ApplyCap(remaining, cap);
                    view.ExpiredDays = remaining - view.CarriedDays;
                    if (!allowed)
                    {
                        view.CarriedDays = 0m;
                        view.ExpiredDays = remaining;
                        view.Note = "الترحيل معطّل حسب السياسة (Leave.AllowCarryOver).";
                    }
                    else if (cap == 0m)
                    {
                        view.CarriedDays = 0m;
                        view.ExpiredDays = remaining;
                        view.Note = "سقف الترحيل = 0 لهذا النوع — لا ترحيل.";
                    }
                    else if (expiryDays > 0)
                    {
                        view.Note = "صلاحية الرصيد المرحّل: " + expiryDays + " يومًا.";
                    }
                    view.AlreadyCarried = HasCarryForwardOut(view.EmployeeId,
                        type.LeaveTypeId, targetYear - 1);
                    if (view.AlreadyCarried)
                    {
                        view.Note = "سبق ترحيل هذا الرصيد — التكرار مستحيل (idempotent).";
                    }
                    view.EmployeeName = EmployeeName(names, view.EmployeeId);
                    result.Add(view);
                }
            }
            return result;
        }

        /// <summary>Runs the carry-forward into <paramref name="targetYear"/>:
        /// one atomic (out/in) ledger pair per employee/type. Returns the
        /// number of movements actually executed. Permission "Leaves.Adjust"
        /// (the same key that guards balance adjustments - a carry-forward IS
        /// a documented balance settlement), and the DAL re-checks nothing
        /// here because the idempotency guard lives inside the transaction.</summary>
        public static int Run(int targetYear)
        {
            AppContext.RequirePermission("Leaves.Adjust");
            if (targetYear <= 1900 || targetYear > 2200)
            {
                throw new BusinessException("سنة الترحيل غير صالحة: " + targetYear + ".");
            }
            if (!SettingsBLL.GetBool(LeaveBLL.CarryOverKey, true))
            {
                throw new BusinessException("الترحيل معطّل حسب السياسة (Leave.AllowCarryOver) — فعّله أولًا من شاشة سياسات الإجازات.");
            }
            string userName = AppContext.CurrentUser == null ? "" : AppContext.CurrentUser.Username;
            int expiryDays = SettingsBLL.GetInt(ExpiryDaysKey, 0);
            int executed = 0;
            Dictionary<int, string> names = new Dictionary<int, string>();
            foreach (LeaveType type in LeaveDAL.GetTypes())
            {
                if (!LeaveBLL.IsBalanceType(type))
                {
                    continue;
                }
                decimal cap = MaxDaysFor(type.LeaveTypeCode);
                List<LeaveBalance> rows = LeaveDAL.ListBalancesForYear(targetYear - 1,
                    type.LeaveTypeId);
                foreach (LeaveBalance row in rows)
                {
                    if (row == null || row.EmployeeId == null)
                    {
                        continue;
                    }
                    decimal carried = ApplyCap(row.Remaining ?? 0m, cap);
                    if (carried <= 0m)
                    {
                        continue;
                    }
                    // fresh read inside the run (the preview may be stale)
                    LeaveBalance oldRow = LeaveDAL.GetBalance(row.EmployeeId.Value,
                        targetYear - 1, type.LeaveTypeId);
                    if (oldRow == null)
                    {
                        continue;
                    }
                    LeaveBalance newRow = LeaveBLL.GetOrInitBalance(row.EmployeeId.Value,
                        targetYear, type.LeaveTypeId);
                    // consume the carried days from the old year...
                    oldRow.UsedDays = (oldRow.UsedDays ?? 0m) + carried;
                    oldRow.Remaining = (oldRow.Remaining ?? 0m) - carried;
                    if (oldRow.Remaining < 0m)
                    {
                        oldRow.Remaining = 0m;
                    }
                    string notes = "ترحيل رصيد السنة " + (targetYear - 1) + " إلى " + targetYear +
                        " — " + type.TypeName;
                    if (expiryDays > 0)
                    {
                        notes += " — تنتهي صلاحيته بعد " + expiryDays + " يومًا";
                    }
                    int ledgerId = LeaveDAL.ApplyCarryForward(oldRow, newRow, carried,
                        userName, notes);
                    if (ledgerId > 0)
                    {
                        // ...and add them to the new year (documented by CarryForwardIn)
                        newRow.QuotaDays = (newRow.QuotaDays ?? 0m) + carried;
                        newRow.Remaining = (newRow.Remaining ?? 0m) + carried;
                        LeaveDAL.UpsertBalance(newRow);
                        executed++;
                        AuditBLL.Log("Leave.CarryForward", "LeaveLedger",
                            ledgerId.ToString(), null,
                            "Employee=" + row.EmployeeId + ", Type=" + type.LeaveTypeCode +
                            ", Days=" + carried + ", From=" + (targetYear - 1) + " To=" + targetYear);
                    }
                }
            }
            if (executed > 0)
            {
                AuditBLL.Log("Leave.CarryForwardRun", "LeaveBalances",
                    targetYear.ToString(), null, executed + " حركة ترحيل");
            }
            return executed;
        }

        private static bool HasCarryForwardOut(int employeeId, int leaveTypeId, int fiscalYear)
        {
            List<LeaveLedgerEntry> entries = LeaveLedgerDAL.List(employeeId, leaveTypeId,
                fiscalYear, 1, LeaveWorkflowBLL.EntryCarryForwardOut);
            foreach (LeaveLedgerEntry entry in entries)
            {
                if (entry != null && string.Equals(entry.EntryKind,
                    LeaveWorkflowBLL.EntryCarryForwardOut, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static string EmployeeName(Dictionary<int, string> cache, int employeeId)
        {
            string name;
            if (cache.TryGetValue(employeeId, out name))
            {
                return name;
            }
            Employee employee = EmployeeDAL.GetById(employeeId);
            name = employee == null ? ("#" + employeeId) :
                (employee.FullNameAr ?? "") + " (" + (employee.EmployeeCode ?? "") + ")";
            cache[employeeId] = name;
            return name;
        }
    }
}
