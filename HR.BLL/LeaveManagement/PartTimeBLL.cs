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
    /// Part-time service (rule 11): CRUD for employment periods with the
    /// three ratios stored per period, overlap rejection and the mapping of
    /// periods into engine EntitlementPeriodInput rows. The default 65% ratio
    /// comes from the policy, never from the code (rule 11.1).
    /// </summary>
    public static class PartTimeBLL
    {
        public static List<PartTimePeriod> ListByEmployee(int employeeId)
        {
            return PartTimeDAL.ListByEmployee(employeeId);
        }

        /// <summary>Pure mapping helper (unit-tested, LW6): stored periods become
        /// engine entitlement periods for one fiscal window.</summary>
        public static List<EntitlementPeriodInput> ToEntitlementPeriods(
            List<PartTimePeriod> periods, DateTime fiscalStart, DateTime fiscalEnd)
        {
            List<EntitlementPeriodInput> result = new List<EntitlementPeriodInput>();
            if (periods == null)
            {
                return result;
            }
            for (int i = 0; i < periods.Count; i++)
            {
                PartTimePeriod period = periods[i];
                if (period.StartDate == null || period.EndDate == null)
                {
                    continue;
                }
                DateTime start = period.StartDate.Value > fiscalStart ? period.StartDate.Value : fiscalStart;
                DateTime end = period.EndDate.Value < fiscalEnd ? period.EndDate.Value : fiscalEnd;
                if (end < start)
                {
                    continue; // outside the requested fiscal window
                }
                EntitlementPeriodInput input = new EntitlementPeriodInput();
                input.StartDate = start;
                input.EndDate = end;
                input.OrdinaryRatio = period.OrdinaryRatio ?? 1m;
                input.CasualRatio = period.CasualRatio ?? 1m;
                input.Reason = "عمل بعض الوقت " +
                    (period.OrdinaryRatio ?? 1m).ToString("0%", CultureInfo.InvariantCulture);
                input.DecisionSource = string.IsNullOrEmpty(period.DecisionNo) ?
                    "فترة عمل بعض الوقت" : "القرار رقم " + period.DecisionNo;
                input.ExemptFromReduction = false;
                result.Add(input);
            }
            return result;
        }

        /// <summary>
        /// Full entitlement preview for one employee fiscal year: base balances
        /// x the per-day ratio map built from the stored part-time periods
        /// (rules 6.2/11.3). Read-only - used by the balances screen.
        /// </summary>
        public static EntitlementResult EntitlementPreview(int employeeId, int year,
            decimal baseOrdinaryDays, decimal baseCasualDays)
        {
            DateTime fiscalStart = LeaveBLL.FiscalStart(year).Date;
            DateTime fiscalEnd = LeaveBLL.FiscalStart(year + 1).Date.AddDays(-1);
            List<EntitlementPeriodInput> periods = ToEntitlementPeriods(
                PartTimeDAL.ListOverlapping(employeeId, fiscalStart, fiscalEnd),
                fiscalStart, fiscalEnd);
            LeavePolicy policy = new LeavePolicy();
            return EntitlementCalculator.Calculate(fiscalStart, fiscalEnd,
                baseOrdinaryDays, baseCasualDays, periods, policy);
        }

        public static int Add(PartTimePeriod period)
        {
            AppContext.RequirePermission("Leaves.PartTime");
            Validate(period);
            if (PartTimeDAL.ListByEmployee(period.EmployeeId ?? 0).Exists(
                delegate(PartTimePeriod other)
                {
                    return other.StartDate != null && other.EndDate != null &&
                        period.StartDate != null && period.EndDate != null &&
                        period.StartDate.Value <= other.EndDate.Value &&
                        period.EndDate.Value >= other.StartDate.Value;
                }))
            {
                throw new BusinessException("توجد فترة عمل بعض الوقت متداخلة لهذا الموظف — عدّل الفترة القائمة بدلًا من إضافة فترة متداخلة.");
            }
            period.CreatedBy = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            int periodId = PartTimeDAL.Insert(period);
            AuditBLL.Log("Leave.PartTimeAdd", "PartTimePeriods", periodId.ToString(), null,
                "الموظف=" + period.EmployeeId + "، من=" + period.StartDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                "، إلى=" + period.EndDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                "، نسبة الاعتيادية=" + (period.OrdinaryRatio ?? 1m).ToString(CultureInfo.InvariantCulture));
            return periodId;
        }

        public static void Update(int periodId, PartTimePeriod period)
        {
            AppContext.RequirePermission("Leaves.PartTime");
            Validate(period);
            PartTimeDAL.Update(periodId, period);
            AuditBLL.Log("Leave.PartTimeUpdate", "PartTimePeriods", periodId.ToString(), null,
                "من=" + period.StartDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                "، إلى=" + period.EndDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                "، نسبة الاعتيادية=" + (period.OrdinaryRatio ?? 1m).ToString(CultureInfo.InvariantCulture));
        }

        private static void Validate(PartTimePeriod period)
        {
            if (period == null || period.EmployeeId == null || period.EmployeeId.Value <= 0)
            {
                throw new BusinessException("الموظف مطلوب لفترة العمل بعض الوقت.");
            }
            if (period.StartDate == null || period.EndDate == null || period.EndDate.Value < period.StartDate.Value)
            {
                throw new BusinessException("تاريخا الفترة غير صالحين — النهاية قبل البداية.");
            }
            if ((period.OrdinaryRatio ?? -1m) < 0m || (period.OrdinaryRatio ?? 0m) > 1m ||
                (period.CasualRatio ?? -1m) < 0m || (period.CasualRatio ?? 0m) > 1m)
            {
                throw new BusinessException("نسب الاستحقاق يجب أن تكون بين 0% و100%.");
            }
        }
    }
}
