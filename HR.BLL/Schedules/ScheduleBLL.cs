using System;
using System.Collections.Generic;
using System.Globalization;
using HR.DAL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.BLL
{
    /// <summary>Full snapshot of one monthly schedule grid handed to the UI.</summary>
    public class MonthData
    {
        /// <summary>Schedule header id; null when the month has no header yet.</summary>
        public int? ScheduleId { get; set; }

        /// <summary>Year of the schedule.</summary>
        public int Year { get; set; }

        /// <summary>Month of the schedule.</summary>
        public int Month { get; set; }

        /// <summary>True when the month is locked (a hard lock: nothing can be added or modified in the month until it is unlocked with a reason).</summary>
        public bool IsLocked { get; set; }

        /// <summary>Employees included in this view (active, filtered).</summary>
        public List<Employee> Employees { get; set; }

        /// <summary>All shifts by id (templates used by the grid).</summary>
        public Dictionary<int, Shift> Shifts { get; set; }

        /// <summary>Cell map: EmployeeId → DayNumber (1-based) → ShiftId.</summary>
        public Dictionary<int, Dictionary<int, int>> Cells { get; set; }
    }

    /// <summary>
    /// Monthly schedule business rules (rules 7/8). The grid itself lives in the UI,
    /// but every write and every validation rule passes through this class —
    /// never through the form: category anti-mixing (BR-09), ≤ 24 continuous hours,
    /// weekly bounds 36–42 (configurable via Sch.* settings), lock enforcement
    /// and audit logging.
    /// </summary>
    public static partial class ScheduleBLL
    {
        public static MonthData LoadMonth(int year, int month, int? departmentId, int? sectionId)
        {
            ValidatePeriod(year, month);

            MonthData data = new MonthData();
            data.Year = year;
            data.Month = month;

            EmployeeSearchFilter filter = new EmployeeSearchFilter();
            filter.Status = EmployeeBLL.StatusActive;
            filter.DepartmentId = departmentId;
            filter.SectionId = sectionId;
            filter.PageSize = 5000;
            data.Employees = EmployeeBLL.Search(filter);

            List<Shift> shiftList = ShiftBLL.GetAll(false);
            data.Shifts = new Dictionary<int, Shift>();
            foreach (Shift shift in shiftList)
            {
                data.Shifts[shift.ShiftId] = shift;
            }

            MonthlySchedule schedule = ScheduleDAL.GetSchedule(year, month);
            data.ScheduleId = schedule == null ? (int?)null : schedule.ScheduleId;
            data.Cells = new Dictionary<int, Dictionary<int, int>>();
            if (schedule != null)
            {
                foreach (ScheduleDetail detail in ScheduleDAL.GetDetails(schedule.ScheduleId))
                {
                    if (detail.EmployeeId == null || detail.DayNumber == null || detail.ShiftId == null)
                    {
                        continue;
                    }
                    if (!data.Cells.ContainsKey(detail.EmployeeId.Value))
                    {
                        data.Cells[detail.EmployeeId.Value] = new Dictionary<int, int>();
                    }
                    data.Cells[detail.EmployeeId.Value][detail.DayNumber.Value] = detail.ShiftId.Value;
                }
            }

            MonthlyShiftLock lockRow = ScheduleDAL.GetLock(year, month);
            data.IsLocked = lockRow != null && lockRow.IsLocked == true;
            return data;
        }

        /// <summary>Whether a month is currently locked (without loading the full grid).</summary>
        public static bool IsLocked(int year, int month)
        {
            MonthlyShiftLock lockRow = ScheduleDAL.GetLock(year, month);
            return lockRow != null && lockRow.IsLocked == true;
        }

        /// <summary>
        /// Saves the supplied cells for the employees that carry them. Locked months
        /// reject non-Admin saves (rule 7); Admin saves are audit-flagged. All rule-8
        /// validations run before any DB write.
        /// </summary>
        public static void SaveMonth(int year, int month, List<Employee> employees,
            Dictionary<int, Dictionary<int, int>> cells, Dictionary<int, Shift> shifts)
        {
            SaveMonth(year, month, employees, cells, shifts, false);
        }

        /// <summary>
        /// Full save with the pre-approved continuous-overrun door (RosterCore
        /// lesson): when the grid contains a continuous-work stretch beyond
        /// Sch.MaxContinuousHours, the UI may re-save with allowContinuousOverrun
        /// only for holders of "Schedule.Unlock"; the bypass is audit-flagged.
        /// </summary>
        public static void SaveMonth(int year, int month, List<Employee> employees,
            Dictionary<int, Dictionary<int, int>> cells, Dictionary<int, Shift> shifts,
            bool allowContinuousOverrun)
        {
            AppContext.RequirePermission("Schedule.Edit");
            ValidatePeriod(year, month);
            if (cells == null || cells.Count == 0)
            {
                throw new BusinessException("لا يوجد جدول لحفظه.");
            }
            if (IsLocked(year, month))
            {
                throw new BusinessException("الشهر " + year + "-" + month + " مُقفل — لا يمكن الإضافة أو التعديل على أي بيانات فيه.\nللتعديل: افتح الشهر من شاشة أقفال الأشهر مع تسجيل السبب (يُسجَّل في سجل العمليات).");
            }
            ValidateCells(year, month, employees, cells, shifts, allowContinuousOverrun);

            int? userId = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            MonthlySchedule schedule = ScheduleDAL.GetSchedule(year, month);
            int scheduleId = schedule == null ? ScheduleDAL.InsertSchedule(year, month, userId) : schedule.ScheduleId;

            Dictionary<int, Employee> byId = new Dictionary<int, Employee>();
            foreach (Employee employee in employees)
            {
                byId[employee.EmployeeId] = employee;
            }
            int savedEmployees = 0;
            foreach (KeyValuePair<int, Dictionary<int, int>> pair in cells)
            {
                if (!byId.ContainsKey(pair.Key))
                {
                    continue;
                }
                ScheduleDAL.ReplaceEmployeeDetails(scheduleId, pair.Key, pair.Value);
                savedEmployees++;
            }

            string newSummary = "Year=" + year + ", Month=" + month + ", Employees=" + savedEmployees +
                                ", Rows=" + CountCells(cells) +
                                (allowContinuousOverrun ? ", ContinuousOverrun=PreApproved" : "");
            AuditBLL.Log("Schedule.Save", "ScheduleDetails",
                year + "-" + month, null, newSummary);
        }

        /// <summary>Locks a month (permission "Schedule.Approve"); audited.</summary>
        public static void LockMonth(int year, int month)
        {
            AppContext.RequirePermission("Schedule.Approve");
            ValidatePeriod(year, month);
            int? userId = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            ScheduleDAL.SetLock(year, month, true, userId, null);
            AuditBLL.Log("Schedule.Lock", "MonthlyShiftLocks", year + "-" + month, null, "IsLocked=True");
        }

        /// <summary>Unlocks a month (permission "Schedule.Unlock") with a mandatory reason; audited.</summary>
        public static void UnlockMonth(int year, int month, string reason)
        {
            AppContext.RequirePermission("Schedule.Unlock");
            ValidatePeriod(year, month);
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new BusinessException("سبب فتح الشهر المقفل إلزامي (يُسجَّل في سجل العمليات).");
            }
            int? userId = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            ScheduleDAL.SetLock(year, month, false, userId, reason.Trim());
            AuditBLL.Log("Schedule.Unlock", "MonthlyShiftLocks", year + "-" + month, "IsLocked=True",
                "IsLocked=False, Reason=" + reason.Trim());
        }

    }
}
