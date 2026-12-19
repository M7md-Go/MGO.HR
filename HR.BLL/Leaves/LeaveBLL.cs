using System;
using System.Collections.Generic;
using HR.BLL.LeaveManagement;
using HR.DAL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.BLL
{
    /// <summary>
    /// Leave management (rule 15): requests with full-day validation, quotas
    /// editable per type and per employee/year, and balances that are always
    /// recomputed from approved requests (no drift). Creating a request needs
    /// any authenticated user; approving or rejecting needs "Leaves.Approve";
    /// every state change is audit-logged. Approved/period data feeds the
    /// attendance engine automatically through AttendanceDAL.LoadApprovedLeaves.
    /// </summary>
    public static class LeaveBLL
    {
        public const string StatusPending = "Pending";
        public const string StatusApproved = "Approved";
        public const string StatusRejected = "Rejected";

        public static List<LeaveType> Types()
        {
            return LeaveDAL.GetTypes();
        }

        public static List<LeaveRequestView> Search(string status, int? employeeId,
            DateTime? fromDate, DateTime? toDate)
        {
            return Search(status, employeeId, fromDate, toDate, null, null);
        }

        /// <summary>U2: optional Section/JobTitle scope (additive; the
        /// four-argument overload keeps every existing caller unchanged).</summary>
        public static List<LeaveRequestView> Search(string status, int? employeeId,
            DateTime? fromDate, DateTime? toDate, int? sectionId, int? jobTitleId)
        {
            return LeaveDAL.SearchRequests(RequireSearchStatus(status), employeeId, fromDate, toDate, 1000,
                sectionId, jobTitleId);
        }

        private static string RequireSearchStatus(string status)
        {
            if (status == StatusPending || status == StatusApproved ||
                status == StatusRejected ||
                status == LeaveWorkflowBLL.StatusPosted ||
                status == LeaveWorkflowBLL.StatusCancelled ||
                string.IsNullOrEmpty(status))
            {
                return string.IsNullOrEmpty(status) ? null : status;
            }
            throw new BusinessException("حالة الإجازة غير معروفة: " + status);
        }

        public static LeaveRequestView GetById(int leaveId)
        {
            return LeaveDAL.GetRequestView(leaveId);
        }

        public static int Create(LeaveRequest request)
        {
            AppContext.RequireAnyPermission(new string[] { "Leave.Create", "Leaves.Approve" });
            ValidateContent(request);
            MonthLockBLL.EnforceOpen(request.StartDate.Value, request.EndDate.Value);
            int leaveTypeId = request.LeaveTypeId ?? 0;
            LeaveType type = LeaveDAL.GetTypeById(leaveTypeId);
            if (type == null)
            {
                throw new BusinessException("نوع الإجازة غير موجود.");
            }
            int userId = CurrentUserId();
            request.DaysCount = ComputeDays(request.EmployeeId ?? 0, type,
                request.StartDate ?? DateTime.MinValue, request.EndDate ?? DateTime.MinValue);
            if (LeaveDAL.HasOverlappingRequests(request.EmployeeId ?? 0,
                request.StartDate ?? DateTime.MinValue, request.EndDate ?? DateTime.MinValue, null))
            {
                throw new BusinessException("يوجد طلب إجازة متداخل مع نفس الفترة لهذا الموظف (معلّق أو معتمد).");
            }
            CheckBalance(request, type, null);
            // central conflict service (rules 14/16.1): blocking conflicts
            // refuse here - the UI is never the only guard; review conflicts
            // are audit-logged so proceeding always leaves a documented trail
            List<LeaveConflict> createConflicts = LeaveConflictBLL.Check(
                request.EmployeeId ?? 0, request.StartDate ?? DateTime.MinValue,
                request.EndDate ?? DateTime.MinValue, null);
            LeaveConflictBLL.Enforce(createConflicts, "Leave.Create");
            int leaveId = LeaveDAL.InsertRequest(request);
            LeaveDAL.UpsertBalance(MaterializeBalance(request.EmployeeId ?? 0,
                (request.StartDate ?? DateTime.Now).Year, leaveTypeId));
            AuditBLL.Log("Leave.Create", "LeaveRequests", leaveId.ToString(), null,
                "Employee=" + request.EmployeeId + ", Type=" + type.LeaveTypeCode +
                ", From=" + request.StartDate.Value.ToString("yyyy-MM-dd") +
                ", To=" + request.EndDate.Value.ToString("yyyy-MM-dd") +
                ", Days=" + request.DaysCount);
            return leaveId;
        }

        public static void Update(int leaveId, LeaveRequest request)
        {
            AppContext.RequireAnyPermission(new string[] { "Leaves.Edit", "Leaves.Approve" });
            ValidateContent(request);
            MonthLockBLL.EnforceOpen(request.StartDate.Value, request.EndDate.Value);
            LeaveRequestView stored = LeaveDAL.GetRequestView(leaveId);
            if (stored == null)
            {
                throw new BusinessException("طلب الإجازة غير موجود.");
            }
            if (stored.Status == StatusApproved)
            {
                throw new BusinessException("لا يمكن تعديل طلب معتمد — ألغه عبر المسؤول الأعلى.");
            }

            if (stored.Status == StatusRejected)
            {
                throw new BusinessException("لا يمكن تعديل طلب مرفوض — يمكن تحديث سبب الرفض فقط من شاشة الإجازات.");
            }
            LeaveType type = LeaveDAL.GetTypeById(request.LeaveTypeId ?? 0);
            if (type == null)
            {
                throw new BusinessException("نوع الإجازة غير موجود.");
            }
            request.DaysCount = ComputeDays(request.EmployeeId ?? 0, type,
                request.StartDate ?? DateTime.MinValue, request.EndDate ?? DateTime.MinValue);
            if (LeaveDAL.HasOverlappingRequests(stored.EmployeeId ?? 0,
                request.StartDate ?? DateTime.MinValue, request.EndDate ?? DateTime.MinValue, leaveId))
            {
                throw new BusinessException("يوجد طلب إجازة متداخل مع نفس الفترة لهذا الموظف.");
            }
            CheckBalanceForUpdate(stored, request, type);
            LeaveDAL.UpdateRequest(leaveId, request.LeaveTypeId ?? 0,
                request.StartDate ?? DateTime.MinValue, request.EndDate ?? DateTime.MinValue,
                request.DaysCount ?? 0, request.Reason);
            LeaveDAL.UpsertBalance(MaterializeBalance(stored.EmployeeId ?? 0,
                (request.StartDate ?? DateTime.Now).Year, request.LeaveTypeId ?? 0));
            AuditBLL.Log("Leave.Update", "LeaveRequests", leaveId.ToString(),
                stored.DaysCount + " يوم (" + stored.StartDate.Value.ToString("yyyy-MM-dd") + ")",
                request.DaysCount + " يوم (" + request.StartDate.Value.ToString("yyyy-MM-dd") + ")");
        }

        public static void Approve(int leaveId)
        {
            AppContext.RequirePermission("Leaves.Approve");
            LeaveRequestView stored = LeaveDAL.GetRequestView(leaveId);
            if (stored == null)
            {
                throw new BusinessException("طلب الإجازة غير موجود.");
            }
            if (stored.Status != StatusPending)
            {
                throw new BusinessException("الاعتماد متاح للطلبات المعلّقة فقط — حالة الطلب الحالية: " + stored.Status + ".");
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
            LeaveRequest request = new LeaveRequest();
            request.EmployeeId = stored.EmployeeId;
            request.LeaveTypeId = stored.LeaveTypeId;
            request.StartDate = stored.StartDate;
            request.EndDate = stored.EndDate;
            CheckBalance(request, type ?? new LeaveType(), leaveId);
            // re-check conflicts at approval time (rule 16.1): the schedule,
            // missions or permissions may have changed since the request
            List<LeaveConflict> approveConflicts = LeaveConflictBLL.Check(
                stored.EmployeeId ?? 0, stored.StartDate ?? DateTime.MinValue,
                stored.EndDate ?? DateTime.MinValue, leaveId);
            LeaveConflictBLL.Enforce(approveConflicts, "Leave.Approve");
            LeaveDAL.SetRequestStatus(leaveId, StatusApproved, CurrentUserId());
            LeaveDAL.UpsertBalance(MaterializeBalance(stored.EmployeeId ?? 0,
                (stored.StartDate ?? DateTime.Now).Year, stored.LeaveTypeId ?? 0));
            AuditBLL.Log("Leave.Approve", "LeaveRequests", leaveId.ToString(), StatusPending, StatusApproved);
        }

        public static void Reject(int leaveId, string rejectReason)
        {
            AppContext.RequirePermission("Leaves.Approve");
            LeaveRequestView stored = LeaveDAL.GetRequestView(leaveId);
            if (stored == null)
            {
                throw new BusinessException("طلب الإجازة غير موجود.");
            }
            if (stored.Status != StatusPending)
            {
                throw new BusinessException("الرفض متاح للطلبات المعلّقة فقط — حالة الطلب الحالية: " + stored.Status + ".");
            }
            if (stored.StartDate != null)
            {
                MonthLockBLL.EnforceOpen(stored.StartDate.Value, stored.EndDate ?? stored.StartDate.Value);
            }
            else if (stored.EndDate != null)
            {
                MonthLockBLL.EnforceOpen(stored.EndDate.Value);
            }
            LeaveDAL.SetRequestStatus(leaveId, StatusRejected, CurrentUserId(), rejectReason);
            AuditBLL.Log("Leave.Reject", "LeaveRequests", leaveId.ToString(), StatusPending,
                StatusRejected + (string.IsNullOrEmpty(rejectReason) ? string.Empty : " — السبب: " + rejectReason));
        }

        public static void SetRejectReason(int leaveId, string rejectReason)
        {
            AppContext.RequirePermission("Leaves.Approve");
            LeaveRequestView stored = LeaveDAL.GetRequestView(leaveId);
            if (stored == null)
            {
                throw new BusinessException("طلب الإجازة غير موجود.");
            }
            if (stored.Status != StatusRejected)
            {
                throw new BusinessException("تحديث سبب الرفض متاح للطلبات المرفوضة فقط.");
            }
            if (stored.StartDate != null)
            {
                MonthLockBLL.EnforceOpen(stored.StartDate.Value, stored.EndDate ?? stored.StartDate.Value);
            }
            else if (stored.EndDate != null)
            {
                MonthLockBLL.EnforceOpen(stored.EndDate.Value);
            }
            LeaveDAL.SetRejectReason(leaveId, rejectReason);
            AuditBLL.Log("Leave.RejectReason", "LeaveRequests", leaveId.ToString(),
                stored.RejectReason, rejectReason);
        }

        public static LeaveBalance GetOrInitBalance(int employeeId, int year, int leaveTypeId)
        {
            return MaterializeBalance(employeeId, year, leaveTypeId);
        }

        /// <summary>Number of stored balance rows for one balance year - the
        /// fiscal-years screen reads it through this BLL wrapper (HR.UI must
        /// not reach HR.DAL directly).</summary>
        public static int CountBalances(int year)
        {
            return LeaveDAL.CountBalances(year);
        }

        /// <summary>Latest policy-version records for the policies screen -
        /// same UI-to-BLL-only rule as above.</summary>
        public static List<LeavePolicyVersionRecord> PolicyVersions(int maxRows)
        {
            return LeavePolicyVersionDAL.List(maxRows);
        }

        public static List<LeaveBalance> Balances(int employeeId, int year)
        {
            List<LeaveBalance> balances = new List<LeaveBalance>();
            foreach (LeaveType type in LeaveDAL.GetTypes())
            {
                balances.Add(MaterializeBalance(employeeId, year, type.LeaveTypeId));
            }
            return balances;
        }

        /// <summary>Setting key listing the quota-managed leave type codes.</summary>
        public const string BalanceTypesKey = "Leave.BalanceTypes";
        public const string CarryOverKey = "Leave.AllowCarryOver";

        /// <summary>
        /// Fiscal-year start (MM-dd). The leave-balance ledger is a FISCAL
        /// year, not a calendar one: the balance year label is the year the
        /// fiscal year STARTS in (default "07-01" → fiscal 2025 = 2025-07-01
        /// → 2026-06-30), per the owner's definition 1/7 → 30/6.
        /// </summary>
        public const string FiscalYearKey = "Leave.FiscalYearStart";

        private static int[] ParseFiscalStart()
        {
            string configured = SettingsBLL.GetString(FiscalYearKey, "07-01");
            string[] parts = (configured ?? "").Trim().Split('-');
            int month = 7;
            int day = 1;
            if (parts.Length == 2)
            {
                int parsedMonth;
                int parsedDay;
                if (int.TryParse(parts[0], out parsedMonth) && parsedMonth >= 1 && parsedMonth <= 12)
                {
                    month = parsedMonth;
                }
                if (int.TryParse(parts[1], out parsedDay) && parsedDay >= 1 && parsedDay <= 28)
                {
                    day = parsedDay;
                }
            }
            return new int[] { month, day };
        }

        /// <summary>First DAY of the fiscal year whose balance label is <paramref name="balanceYear"/>.</summary>
        public static DateTime FiscalStart(int balanceYear)
        {
            int[] monthDay = ParseFiscalStart();
            return new DateTime(balanceYear, monthDay[0], monthDay[1]);
        }

        /// <summary>Pure core of the fiscal-end rule (phase 6 UI6e): the fiscal
        /// year ends on the day BEFORE the next fiscal year starts - so the
        /// default 07-01 configuration gives fiscal 2025 = 2025-07-01 through
        /// 2026-06-30. Kept pure over an explicit start so the rule is
        /// testable without the settings store.</summary>
        public static DateTime FiscalEndFromStart(DateTime fiscalStart)
        {
            return fiscalStart.Date.AddYears(1).AddDays(-1);
        }

        /// <summary>Last DAY of the fiscal year whose balance label is
        /// <paramref name="balanceYear"/>. Single-sourced here (phase 6 UI6e) -
        /// the "next fiscal start minus one day" expression used to be
        /// duplicated inline in PartTimeBLL, FrmFiscalYears, FrmLeaveBalances
        /// and FrmReports; they all delegate now.</summary>
        public static DateTime FiscalEnd(int balanceYear)
        {
            return FiscalEndFromStart(FiscalStart(balanceYear));
        }

        /// <summary>
        /// Balance label of the fiscal year a given date belongs to
        /// (dates before 1/7 belong to the fiscal year that started the previous year).
        /// </summary>
        public static int BalanceYearFor(DateTime date)
        {
            return date.Date >= FiscalStart(date.Year).Date ? date.Year : date.Year - 1;
        }

        /// <summary>Codes of types managed through a yearly quota (default: Annual, Casual).</summary>
        public static List<string> BalanceTypeCodes()
        {
            string configured = SettingsBLL.GetString(BalanceTypesKey, "Annual,Casual");
            List<string> codes = new List<string>();
            foreach (string part in configured.Split(','))
            {
                string token = (part ?? string.Empty).Trim();
                if (token.Length > 0)
                {
                    codes.Add(token);
                }
            }
            return codes;
        }

        /// <summary>Public so the posting/ledger services apply the same
        /// carry-over pool rule as the balance screen (one definition only).</summary>
        public static bool IsBalanceType(LeaveType type)
        {
            if (type == null || string.IsNullOrEmpty(type.LeaveTypeCode))
            {
                return false;
            }
            foreach (string code in BalanceTypeCodes())
            {
                if (string.Equals(code, type.LeaveTypeCode, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Annual balances grid: one row per quota type with the previous-years
        /// carry-over pool (configurable through "Leave.AllowCarryOver").
        /// </summary>
        public static List<LeaveBalanceView> BalanceGrid(int employeeId, int year)
        {
            List<LeaveBalanceView> rows = new List<LeaveBalanceView>();
            bool carryOverEnabled = SettingsBLL.GetBool(CarryOverKey, true);
            foreach (LeaveType type in LeaveDAL.GetTypes())
            {
                if (!IsBalanceType(type))
                {
                    continue;
                }
                LeaveBalance balance = MaterializeBalance(employeeId, year, type.LeaveTypeId);
                LeaveBalanceView view = new LeaveBalanceView();
                view.LeaveTypeId = type.LeaveTypeId;
                view.TypeCode = type.LeaveTypeCode;
                view.TypeName = type.TypeName;
                view.QuotaDays = balance.QuotaDays ?? 0;
                view.UsedDays = balance.UsedDays ?? 0;
                view.YearRemaining = Math.Max(0m, view.QuotaDays - view.UsedDays);
                view.CarryOverDays = carryOverEnabled
                    ? LeaveDAL.CarryOver(employeeId, year, type.LeaveTypeId)
                    : 0m;
                view.TotalAvailable = view.YearRemaining + view.CarryOverDays;
                rows.Add(view);
            }
            return rows;
        }

        /// <summary>
        /// Special leaves grid: all non-quota types (sick, maternity, childcare…)
        /// tracked by their actual approved usage in the year and over all years.
        /// </summary>
        public static List<LeaveTypeUsageView> SpecialUsage(int employeeId, int year)
        {
            List<LeaveTypeUsageView> rows = new List<LeaveTypeUsageView>();
            foreach (LeaveType type in LeaveDAL.GetTypes())
            {
                if (IsBalanceType(type))
                {
                    continue;
                }
                LeaveTypeUsageView view = new LeaveTypeUsageView();
                view.LeaveTypeId = type.LeaveTypeId;
                view.TypeCode = type.LeaveTypeCode;
                view.TypeName = type.TypeName;
                view.AnnualDays = type.AnnualDays;
                view.RequiresDocValue = type.RequiresDoc;
                decimal[] stats = LeaveDAL.ApprovedRequestStatsInWindow(employeeId, type.LeaveTypeId,
                    FiscalStart(year).Date, FiscalStart(year + 1).Date);
                view.ApprovedRequests = (int)stats[0];
                view.UsedDays = stats[1];
                view.LifetimeDays = LeaveDAL.UsedDaysAllYears(employeeId, type.LeaveTypeId);
                rows.Add(view);
            }
            return rows;
        }

        /// <summary>Carry-over pool currently usable for one employee/type/year (0 when disabled).</summary>
        public static decimal UsableCarryOver(int employeeId, int year, LeaveType type)
        {
            if (type == null || !SettingsBLL.GetBool(CarryOverKey, true))
            {
                return 0m;
            }
            return LeaveDAL.CarryOver(employeeId, year, type.LeaveTypeId);
        }

        /// <summary>Edits a type quota (rule 15: values adjustable); gated by "Leaves.Approve".</summary>
        public static void SaveTypeQuota(int leaveTypeId, int? annualDays, bool? isPaid, bool? requiresDoc)
        {
            AppContext.RequirePermission("Leaves.Approve");
            LeaveType type = LeaveDAL.GetTypeById(leaveTypeId);
            if (type == null)
            {
                throw new BusinessException("نوع الإجازة غير موجود.");
            }
            if (annualDays == null || annualDays.Value < 0 || annualDays.Value > 365)
            {
                throw new BusinessException("الرصيد السنوي يجب أن يكون بين 0 و 365 يوماً.");
            }
            LeaveDAL.UpdateTypeQuota(leaveTypeId, annualDays, isPaid, requiresDoc);
            AuditBLL.Log("Leave.TypeUpdate", "LeaveTypes", leaveTypeId.ToString(),
                type.AnnualDays.ToString(), annualDays.ToString());
        }

        /// <summary>
        /// Edits one employee/year quota (rule 15: per-employee adjustment).
        /// UsedDays stays recomputed from approved requests; only the quota
        /// changes. Gated by "Leaves.Approve" and audit-logged.
        /// </summary>
        public static void SaveEmployeeQuota(int employeeId, int year, int leaveTypeId, decimal quotaDays)
        {
            AppContext.RequireAnyPermission(new string[] { "Leaves.Approve", "Leaves.Balances" });
            LeaveType type = LeaveDAL.GetTypeById(leaveTypeId);
            if (type == null)
            {
                throw new BusinessException("نوع الإجازة غير موجود.");
            }
            if (quotaDays < 0m || quotaDays > 365m)
            {
                throw new BusinessException("الرصيد يجب أن يكون بين 0 و 365 يومًا.");
            }
            LeaveBalance balance = MaterializeBalance(employeeId, year, leaveTypeId);
            decimal oldQuota = balance.QuotaDays ?? 0m;
            balance.QuotaDays = quotaDays;
            balance.Remaining = quotaDays - (balance.UsedDays ?? 0);
            LeaveDAL.UpsertBalance(balance);
            AuditBLL.Log("Leave.EmployeeQuota", "LeaveBalances",
                employeeId + "/" + year + "/" + leaveTypeId,
                oldQuota.ToString(), quotaDays.ToString());
        }

        private static void ValidateContent(LeaveRequest request)
        {
            if (request == null || request.EmployeeId == null || request.EmployeeId.Value <= 0)
            {
                throw new BusinessException("اختر موظفاً أولاً (الرقم غير صالح).");
            }
            if (request.LeaveTypeId == null || request.LeaveTypeId.Value <= 0)
            {
                throw new BusinessException("اختر نوع الإجازة.");
            }
            if (request.StartDate == null || request.EndDate == null)
            {
                throw new BusinessException("حدد تاريخ البداية والنهاية.");
            }
            if (request.EndDate.Value.Date < request.StartDate.Value.Date)
            {
                throw new BusinessException("تاريخ النهاية قبل تاريخ البداية.");
            }
        }

        /// <summary>
        /// Leave deduction follows the shift of every leave day (order aa2c7e45):
        /// a 6h or 7h shift counts as 1.0 day, 9h as 1.5 days and 12h as 2.0 days.
        /// The shift is read from the employee's monthly schedule; days without a
        /// scheduled cell (unassigned monthly schedule) default to 1.0 day, and
        /// weekly-rest days (shift code "FR") deduct nothing.
        /// </summary>
        private static decimal SumDeduction(int employeeId, DateTime startDate, DateTime endDate)
        {
            decimal total = 0m;
            Dictionary<string, MonthData> monthCache = new Dictionary<string, MonthData>();
            DateTime cursor = startDate.Date;
            while (cursor <= endDate.Date)
            {
                MonthData month = LoadMonthCached(monthCache, cursor.Year, cursor.Month);
                int shiftId;
                if (month != null && month.Cells.ContainsKey(employeeId) &&
                    month.Cells[employeeId].TryGetValue(cursor.Day, out shiftId))
                {
                    Shift shift;
                    month.Shifts.TryGetValue(shiftId, out shift);
                    total += DeductionForShift(shift);
                }
                else
                {
                    total += 1m;
                }
                cursor = cursor.AddDays(1);
            }
            return total;
        }

        /// <summary>Half-day deductible for one shift: 6-7h = 1.0, 9h = 1.5, 12h = 2.0.</summary>
        private static decimal DeductionForShift(Shift shift)
        {
            if (shift == null)
            {
                return 1m;
            }
            if (string.Equals(shift.ShiftCode ?? string.Empty, "FR", StringComparison.OrdinalIgnoreCase))
            {
                return 0m;
            }
            float hours = shift.DurationHrs != null ? shift.DurationHrs.Value :
                (shift.NormalHours != null ? shift.NormalHours.Value : 8f);
            if (hours <= 0f)
            {
                return 1m;
            }
            decimal deduction = Math.Floor(((decimal)hours / 6m) * 2m) * 0.5m;
            return deduction < 0.5m ? 0.5m : deduction;
        }

        /// <summary>Leave-engine policy keys (prompt 22): every variable rule is
        /// settings-backed - NO policy number is a constant inside the engine.</summary>
        public const string CasualMaxDaysKey = "Leave.CasualMaxDays";
        public const string OrdinaryHolidayExcludedKey = "Leave.OrdinaryHolidayExcluded";
        public const string OrdinaryRejectShiftedRestKey = "Leave.OrdinaryRejectShiftedRest";

        /// <summary>
        /// Builds the engine policy from the settings store (defaults = the
        /// documented rules: holiday excluded, decisive shift-rest rejection,
        /// casual maximum 2 entitled days per request).
        /// </summary>
        private static LeaveEngine.LeavePolicy EnginePolicy()
        {
            LeaveEngine.LeavePolicy policy = new LeaveEngine.LeavePolicy();
            policy.CasualMaxDays = (decimal)SettingsBLL.GetDouble(CasualMaxDaysKey, 2d);
            policy.OrdinaryHolidayExcluded = SettingsBLL.GetBool(OrdinaryHolidayExcludedKey, true);
            policy.OrdinaryRejectShiftedRest = SettingsBLL.GetBool(OrdinaryRejectShiftedRestKey, true);
            return policy;
        }

        /// <summary>
        /// Central day computation (prompt 4.1/4.2): the Ordinary type runs the
        /// new per-day engine (classification, holiday exclusion, decisive
        /// rejection of rest/holiday days carrying a work shift), the Casual
        /// type runs its own independent calculator (rest/holidays never count,
        /// configurable maximum entitled days), and every OTHER type keeps the
        /// legacy shift-based deduction - backward compatible, nothing else
        /// changes. The decisive rejection is raised HERE (engine result), not
        /// only in the UI (prompt 7.3).
        /// </summary>
        private static decimal ComputeDays(int employeeId, LeaveType type,
            DateTime startDate, DateTime endDate)
        {
            string code = (type == null || type.LeaveTypeCode == null) ? "" : type.LeaveTypeCode;
            LeaveEngine.LeavePolicy policy = EnginePolicy();
            if (string.Equals(code, "Annual", StringComparison.OrdinalIgnoreCase))
            {
                LeaveEngine.OrdinaryLeaveResult result = LeaveEngine.OrdinaryLeaveCalculator.Calculate(
                    BuildDayInputs(employeeId, startDate, endDate), policy);
                if (!result.Allowed)
                {
                    throw new BusinessException(result.RejectReason);
                }
                return LeaveEngine.Rounding.Apply(result.DeductedDays, policy.OrdinaryRounding);
            }
            if (string.Equals(code, "Casual", StringComparison.OrdinalIgnoreCase))
            {
                LeaveEngine.CasualLeaveResult result = LeaveEngine.CasualLeaveCalculator.Calculate(
                    BuildDayInputs(employeeId, startDate, endDate), policy);
                if (!result.Allowed)
                {
                    throw new BusinessException(result.RejectReason);
                }
                return LeaveEngine.Rounding.Apply(result.EntitledDays, policy.CasualRounding);
            }
            return SumDeduction(employeeId, startDate, endDate);
        }

        /// <summary>
        /// Adapter: builds the pure day inputs the engine consumes from the
        /// EXISTING schedule and public-holiday sources only - no parallel
        /// schedule source is created (prompt 7.5/7.6/16). A cell holding the
        /// FR rest shift or NO cell at all means "no work shift"; any other
        /// cell means a work shift with its scheduled hours. Official holidays
        /// come from the central PublicHolidays table (recurring rows match by
        /// month+day) - Friday/Saturday are NEVER assumed holidays.
        /// </summary>
        private static List<LeaveEngine.LeaveDayInput> BuildDayInputs(int employeeId,
            DateTime startDate, DateTime endDate)
        {
            List<LeaveEngine.LeaveDayInput> inputs = new List<LeaveEngine.LeaveDayInput>();
            Dictionary<string, MonthData> monthCache = new Dictionary<string, MonthData>();
            List<PublicHoliday> holidays = PublicHolidayDAL.List(startDate.Date, endDate.Date);
            // weekly rest days come from the SAME config the attendance engine
            // uses (BR-03 / Sch.RestDays) - never assume Friday/Saturday
            List<DayOfWeek> restDays = WeekRestDays.Parse(
                SettingsBLL.GetString(WeekRestDays.SettingKey, WeekRestDays.DefaultDays));
            DateTime cursor = startDate.Date;
            while (cursor <= endDate.Date)
            {
                LeaveEngine.LeaveDayInput input = new LeaveEngine.LeaveDayInput();
                input.Date = cursor;
                input.IsRestDayOfWeek = restDays.Contains(cursor.DayOfWeek);
                MonthData month = LoadMonthCached(monthCache, cursor.Year, cursor.Month);
                int shiftId;
                if (month != null && month.Cells.ContainsKey(employeeId) &&
                    month.Cells[employeeId].TryGetValue(cursor.Day, out shiftId))
                {
                    Shift shift;
                    month.Shifts.TryGetValue(shiftId, out shift);
                    if (shift != null && string.Equals(shift.ShiftCode ?? string.Empty,
                        "FR", StringComparison.OrdinalIgnoreCase))
                    {
                        input.HasWorkShift = false;  // rest cell (FR)
                        input.ShiftCode = "FR";
                    }
                    else
                    {
                        input.HasWorkShift = true;
                        if (shift != null)
                        {
                            input.ShiftCode = shift.ShiftCode;
                            float hours = shift.DurationHrs != null ? shift.DurationHrs.Value :
                                (shift.NormalHours != null ? shift.NormalHours.Value : 8f);
                            input.ShiftHours = (decimal)hours;
                        }
                    }
                }
                // no cell -> unassigned day: HasWorkShift stays false
                PublicHoliday holiday = FindHoliday(holidays, cursor);
                if (holiday != null)
                {
                    input.IsPublicHoliday = true;
                    input.HolidayName = holiday.HolidayName;
                }
                inputs.Add(input);
                cursor = cursor.AddDays(1);
            }
            return inputs;
        }

        /// <summary>Finds the holiday ruling one date (recurring rows match month+day).</summary>
        private static PublicHoliday FindHoliday(List<PublicHoliday> holidays, DateTime date)
        {
            if (holidays == null)
            {
                return null;
            }
            for (int i = 0; i < holidays.Count; i++)
            {
                PublicHoliday holiday = holidays[i];
                if (holiday == null || holiday.HolidayDate == null)
                {
                    continue;
                }
                if (holiday.IsRecurring == true)
                {
                    if (holiday.HolidayDate.Value.Month == date.Month &&
                        holiday.HolidayDate.Value.Day == date.Day)
                    {
                        return holiday;
                    }
                }
                else if (holiday.HolidayDate.Value.Date == date.Date)
                {
                    return holiday;
                }
            }
            return null;
        }

        private static MonthData LoadMonthCached(Dictionary<string, MonthData> cache, int year, int month)
        {
            string key = year + "-" + month;
            if (cache.ContainsKey(key))
            {
                return cache[key];
            }
            MonthData data = ScheduleBLL.LoadMonth(year, month, null, null);
            cache[key] = data;
            return data;
        }

        private static void CheckBalance(LeaveRequest request, LeaveType type, int? excludeLeaveId)
        {
            if (string.Equals(type.LeaveTypeCode, "Hajj", StringComparison.Ordinal))
            {
                decimal lifetime = LeaveDAL.UsedDaysAllYears(request.EmployeeId ?? 0, type.LeaveTypeId);
                if (lifetime > 0)
                {
                    throw new BusinessException("إجازة الحج تُمنح مرة واحدة في العمر — المُستهلَك سابقاً: " + lifetime + " يوماً.");
                }
            }
            int year = BalanceYearFor(request.StartDate ?? DateTime.Now);
            RequireEnteredBalance(request.EmployeeId ?? 0, year, type.LeaveTypeId);
            LeaveBalance balance = MaterializeBalance(request.EmployeeId ?? 0, year, type.LeaveTypeId);
            // quota types may draw from the previous-years carry-over pool;
            // special types keep the plain per-year quota check.
            decimal available = (balance.Remaining ?? 0m) +
                (IsBalanceType(type) ? UsableCarryOver(request.EmployeeId ?? 0, year, type) : 0m);
            if ((request.DaysCount ?? 0) > available)
            {
                throw new BusinessException("الرصيد لا يكفي — المطلوب: " + request.DaysCount +
                    " يوم، المتاح: " + available + " يوم (" + type.TypeName + ").");
            }
        }

        private static void CheckBalanceForUpdate(LeaveRequestView stored, LeaveRequest request, LeaveType type)
        {
            RequireEnteredBalance(stored.EmployeeId ?? 0,
                BalanceYearFor(request.StartDate ?? DateTime.Now), type.LeaveTypeId);
            if (stored.Status != StatusApproved)
            {
                CheckBalance(request, type, stored.LeaveId);
                return;
            }
            int year = BalanceYearFor(request.StartDate ?? DateTime.Now);
            decimal previouslyUsed = LeaveDAL.UsedDaysInWindow(stored.EmployeeId ?? 0, type.LeaveTypeId,
                FiscalStart(year).Date, FiscalStart(year + 1).Date);
            decimal newUsed = previouslyUsed - (stored.DaysCount ?? 0m) + (request.DaysCount ?? 0m);
            LeaveBalance balance = MaterializeBalance(stored.EmployeeId ?? 0, year, type.LeaveTypeId);
            decimal updateAvailable = (balance.QuotaDays ?? 0m) +
                (IsBalanceType(type) ? UsableCarryOver(stored.EmployeeId ?? 0, year, type) : 0m);
            if (newUsed > updateAvailable)
            {
                throw new BusinessException("الرصيد بعد التعديل يتجاوز الحصة — الحصة: " + (balance.QuotaDays ?? 0) +
                    " يوماً، المطلوب: " + newUsed + " يوماً.");
            }
        }

        /// <summary>Owner rule (2026-12-19): quota-managed (balance) types NEVER
        /// get an auto-assumed quota. Entry into a leave of these types is
        /// refused unless an explicit balance row was entered through the
        /// balance screens (see RequireEnteredBalance). This read-only gate
        /// also stops the display paths (FrmLeaveEdit.RefreshBalance,
        /// BalanceGrid, FrmPartTime) from materializing and persisting an
        /// assumed row as a side effect of merely opening a screen.</summary>
        public static void RequireEnteredBalance(int employeeId, int year, int leaveTypeId)
        {
            RequireEnteredBalance(employeeId, year, LeaveDAL.GetTypeById(leaveTypeId));
        }

        private static void RequireEnteredBalance(int employeeId, int year, LeaveType type)
        {
            if (!IsBalanceType(type))
            {
                return;
            }
            if (LeaveDAL.GetBalance(employeeId, year, type.LeaveTypeId) == null)
            {
                throw new BusinessException("لا يوجد رصيد مُدخل لهذا الموظف لنوع الإجازة (" + type.TypeName +
                    ") للسنة المالية " + year + " — لا يُفترَض أي رصيد تلقائيًا. " +
                    "إن كنت تملك صلاحية «Leaves.Approve» أو «Leaves.Balances» فأدخل الرصيد أولًا من شاشة " +
                    "«أرصدة الإجازات» أو «إدخال أرصدة الموظفين»، وإلا فارجع إلى الموظف المختص بإدخال الأرصدة.");
            }
        }

        /// <summary>Rebuilds the balance row from the approved-request SUM (W3 pipeline, no drift).
        /// Owner rule (2026-12-19): for quota-managed types the quota comes ONLY from an
        /// explicitly entered row (never from the type's indicative AnnualDays), and nothing is
        /// persisted when no explicit row exists — display paths stay read-only. Special types
        /// keep the indicative cap and their derived rows (tracked by actual usage).</summary>
        private static LeaveBalance MaterializeBalance(int employeeId, int year, int leaveTypeId)
        {
            LeaveType type = LeaveDAL.GetTypeById(leaveTypeId);
            LeaveBalance existing = LeaveDAL.GetBalance(employeeId, year, leaveTypeId);
            bool balanceType = IsBalanceType(type);
            decimal quota = existing != null && existing.QuotaDays != null ?
                existing.QuotaDays.Value :
                (!balanceType && type != null && type.AnnualDays != null ? (decimal)type.AnnualDays.Value : 0m);
            decimal used = LeaveDAL.UsedDaysInWindow(employeeId, leaveTypeId,
                FiscalStart(year).Date, FiscalStart(year + 1).Date);
            LeaveBalance balance = new LeaveBalance();
            balance.EmployeeId = employeeId;
            balance.YearVal = year;
            balance.LeaveTypeId = leaveTypeId;
            balance.QuotaDays = quota;
            balance.UsedDays = used;
            balance.Remaining = quota - used;
            if (existing != null || !balanceType)
            {
                LeaveDAL.UpsertBalance(balance);
            }
            return balance;
        }

        private static int CurrentUserId()
        {
            return AppContext.CurrentUser == null ? 0 : AppContext.CurrentUser.UserId;
        }
    }
}
