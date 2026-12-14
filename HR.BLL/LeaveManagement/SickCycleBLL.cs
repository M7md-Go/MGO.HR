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
    /// Sick-cycle service (rules 9.2-9.5): resolves the CURRENT 360-day cycle
    /// for an employee from the stored chain anchored to the first work date,
    /// creates the next window only when the consumption date falls beyond
    /// the current one, and records the automatic per-slab split of every
    /// posted sick-leave request. A new cycle is NEVER created per request -
    /// only when the calendar truly renews (strict rule 18).
    /// </summary>
    public static class SickCycleBLL
    {
        /// <summary>
        /// Resolves the cycle governing a consumption date, creating the next
        /// 3-year window when needed. Returns null when the employee has no
        /// first work date on record.
        /// </summary>
        public static SickCycleRecord ResolveCycle(int employeeId, DateTime consumptionDate)
        {
            Employee employee = EmployeeDAL.GetById(employeeId);
            if (employee == null)
            {
                throw new BusinessException("الموظف غير موجود.");
            }
            DateTime? firstWork = employee.FirstWorkDate ?? employee.NominalHireDate;
            if (firstWork == null)
            {
                return null;
            }
            LeavePolicy policy = new LeavePolicy();
            List<SickCycleRecord> cycles = SickCycleDAL.ListByEmployee(employeeId);
            SickCycleRecord current = null;
            for (int i = cycles.Count - 1; i >= 0; i--)
            {
                SickCycleRecord candidate = cycles[i];
                if (candidate.CycleStart != null && candidate.CycleEnd != null &&
                    consumptionDate >= candidate.CycleStart.Value.Date &&
                    consumptionDate <= candidate.CycleEnd.Value.Date)
                {
                    return candidate;
                }
                if (current == null || (candidate.CycleStart != null &&
                    candidate.CycleStart.Value > current.CycleStart.Value))
                {
                    current = candidate;
                }
            }
            // no covering cycle stored: compute the window from the first work date
            SickCycleResult resolution = SickCycleCalculator.Calculate(
                firstWork.Value, consumptionDate, 0, 0m, 0, policy);
            SickCycleRecord record = new SickCycleRecord();
            record.EmployeeId = employeeId;
            record.FirstWorkDate = firstWork.Value;
            record.CycleStart = resolution.CycleStart;
            record.CycleEnd = resolution.CycleEnd;
            record.CycleYears = policy.SickCycleYears;
            record.CreatedAt = DateTime.Now;
            int cycleId = SickCycleDAL.InsertIfAbsent(record);
            if (cycleId < 0)
            {
                // concurrent registration won the race: reload the stored window
                foreach (SickCycleRecord existing in SickCycleDAL.ListByEmployee(employeeId))
                {
                    if (existing.CycleStart != null && existing.CycleStart.Value.Date == resolution.CycleStart.Date)
                    {
                        return existing;
                    }
                }
                return null;
            }
            return SickCycleDAL.GetById(cycleId);
        }

        /// <summary>Total days already consumed inside one cycle (all slabs).</summary>
        public static decimal ConsumedDays(int cycleId)
        {
            decimal total = 0m;
            foreach (SickConsumptionRecord record in SickCycleDAL.ListConsumptions(cycleId))
            {
                total += (record.Slab1Days ?? 0m) + (record.Slab2Days ?? 0m) + (record.Slab3Days ?? 0m);
            }
            return total;
        }

        /// <summary>
        /// Registers the slab split of one POSTED sick-leave request inside
        /// its cycle. The split is computed by the engine (rule 9.5) and
        /// stored verbatim for auditing; no balance arithmetic here.
        /// </summary>
        public static void RegisterConsumption(int employeeId, int leaveId,
            DateTime fromDate, DateTime toDate, decimal requestedDays, decimal ageYears)
        {
            SickCycleRecord cycle = ResolveCycle(employeeId, fromDate);
            if (cycle == null)
            {
                return; // no first work date on record - nothing to anchor a cycle to
            }
            LeavePolicy policy = new LeavePolicy();
            decimal prior = ConsumedDays(cycle.CycleId);
            SickCycleResult result = SickCycleCalculator.Calculate(
                cycle.FirstWorkDate ?? fromDate, fromDate, Convert.ToInt32(Math.Floor(prior)),
                ageYears, Convert.ToInt32(Math.Ceiling(requestedDays)), policy);
            SickConsumptionRecord record = new SickConsumptionRecord();
            record.CycleId = cycle.CycleId;
            record.LeaveId = leaveId;
            record.FromDate = fromDate;
            record.ToDate = toDate;
            record.Slab1Days = 0m;
            record.Slab2Days = 0m;
            record.Slab3Days = 0m;
            decimal remaining = requestedDays;
            for (int i = 0; i < result.Splits.Count && remaining > 0m; i++)
            {
                decimal days = Math.Min(result.Splits[i].Days, remaining);
                if (result.Splits[i].SlabIndex == 1) { record.Slab1Days += days; }
                else if (result.Splits[i].SlabIndex == 2) { record.Slab2Days += days; }
                else { record.Slab3Days += days; }
                remaining -= days;
            }
            SickCycleDAL.InsertConsumption(record);
            AuditBLL.Log("Leave.SickConsumption", "SickConsumptions", leaveId.ToString(),
                null, "الدورة: " + cycle.CycleStart.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                " — الشريحة1: " + record.Slab1Days + "، الشريحة2: " + record.Slab2Days +
                "، الشريحة3: " + record.Slab3Days);
        }

        /// <summary>
        /// Owner-approved posting-cancel reversal: removes the consumption
        /// chunks recorded for one leave request when its POST is cancelled.
        /// The leave ledger keeps its reverse movement untouched (rule 11) -
        /// only this documentation table is reversed, and the removal itself
        /// is written to the audit trail.
        /// </summary>
        public static int ReverseConsumption(int leaveId)
        {
            int deleted = SickCycleDAL.DeleteConsumptionsByLeave(leaveId);
            if (deleted > 0)
            {
                AuditBLL.Log("Leave.SickConsumption.Reversed", "SickConsumptions",
                    leaveId.ToString(), null,
                    "عكس سجل الاستهلاك عند إلغاء الترحيل — عدد السجلات المحذوفة: " + deleted);
            }
            return deleted;
        }

        /// <summary>Stored cycles of one employee (read path for the sick-cycle viewer screen).</summary>
        public static List<SickCycleRecord> CyclesFor(int employeeId)
        {
            return SickCycleDAL.ListByEmployee(employeeId);
        }

        /// <summary>Consumption chunks inside one cycle (read path for the sick-cycle viewer screen).</summary>
        public static List<SickConsumptionRecord> ConsumptionsFor(int cycleId)
        {
            return SickCycleDAL.ListConsumptions(cycleId);
        }

        /// <summary>Cycle state for the sick screen/report: consumed, remaining, window.</summary>
        public static string Describe(SickCycleRecord cycle)
        {
            if (cycle == null)
            {
                return "لا توجد دورة مرضية مسجّلة.";
            }
            decimal consumed = ConsumedDays(cycle.CycleId);
            LeavePolicy policy = new LeavePolicy();
            return "الدورة " + cycle.CycleStart.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                " ← " + cycle.CycleEnd.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                " — المستهلك: " + consumed.ToString(CultureInfo.InvariantCulture) +
                " من " + policy.SickCycleDays.ToString(CultureInfo.InvariantCulture) + " يومًا" +
                " — المتبقي: " + (policy.SickCycleDays - consumed).ToString(CultureInfo.InvariantCulture) + " يومًا";
        }
    }
}
