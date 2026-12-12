using System;
using System.Collections.Generic;
using System.Globalization;
using HR.DAL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.BLL
{
    /// <summary>The monthly-schedule approval chain: Submit/Approve/Reject/Status with their permissions, mandatory reasons, month locking and audit logging.</summary>
    public static partial class ScheduleBLL
    {
        // ---------------- approval chain (RosterCore lesson) ----------------

        /// <summary>Submits the month's schedule for approval ("Schedule.Edit").
        /// Runs the FULL validation grid first — invalid schedules cannot be submitted.</summary>
        public static void SubmitForApproval(int year, int month)
        {
            AppContext.RequirePermission("Schedule.Edit");
            ValidatePeriod(year, month);
            MonthlySchedule schedule = ScheduleDAL.GetSchedule(year, month);
            if (schedule == null)
            {
                throw new BusinessException("لا يوجد جدول لهذا الشهر — احفظه أولاً ثم أرسله للاعتماد.");
            }
            string status = schedule.Status == null ? "Draft" : schedule.Status;
            if (status == "Submitted")
            {
                throw new BusinessException("الجدول مُرسل بالفعل للاعتماد — بانتظار قرار المُعتمِد.");
            }
            if (status == "Approved")
            {
                throw new BusinessException("الجدول معتمد بالفعل — استخدم طلب تعديل الورديات بعد الاعتماد.");
            }
            MonthData monthData = LoadMonth(year, month, null, null);
            if (CountCells(monthData.Cells) == 0)
            {
                throw new BusinessException("الجدول فارغ — لا يمكن إرسال جدول بلا ورديات للاعتماد.");
            }
            ValidateCells(year, month, monthData.Employees, monthData.Cells, monthData.Shifts, false);
            int? userId = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            ScheduleDAL.SetScheduleSubmitted(schedule.ScheduleId, userId);
            ScheduleDAL.InsertApproval(schedule.ScheduleId, "Submitted", userId, null);
            AuditBLL.Log("Schedule.Submit", "MonthlySchedules", year + "-" + month, status, "Submitted");
        }

        /// <summary>Final approval ("Schedule.Approve"); locks the month; audited.</summary>
        public static void ApproveMonth(int year, int month)
        {
            AppContext.RequirePermission("Schedule.Approve");
            ValidatePeriod(year, month);
            MonthlySchedule schedule = ScheduleDAL.GetSchedule(year, month);
            if (schedule == null)
            {
                throw new BusinessException("لا يوجد جدول لهذا الشهر — لا يمكن اعتماد جدول غير محفوظ.");
            }
            string status = schedule.Status == null ? "Draft" : schedule.Status;
            if (status != "Submitted")
            {
                throw new BusinessException("لا يمكن الاعتماد إلا لجدول مُرسل للاعتماد (الحالة الحالية: " + StatusAr(status) + ").");
            }
            int? userId = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            ScheduleDAL.SetScheduleApproved(schedule.ScheduleId, userId);
            ScheduleDAL.InsertApproval(schedule.ScheduleId, "Approved", userId, null);
            ScheduleDAL.SetLock(year, month, true, userId, null);
            AuditBLL.Log("Schedule.Approve", "MonthlySchedules", year + "-" + month, status, "Approved+Locked");
        }

        /// <summary>Rejection ("Schedule.Approve") returns the schedule to Draft with a
        /// MANDATORY reason, unlocks the month and is fully audited.</summary>
        public static void RejectMonth(int year, int month, string reason)
        {
            AppContext.RequirePermission("Schedule.Approve");
            ValidatePeriod(year, month);
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new BusinessException("سبب الرفض إلزامي (يُعرض على مُعدّ الجدول ويُسجَّل في سجل العمليات).");
            }
            MonthlySchedule schedule = ScheduleDAL.GetSchedule(year, month);
            if (schedule == null)
            {
                throw new BusinessException("لا يوجد جدول لهذا الشهر.");
            }
            string status = schedule.Status == null ? "Draft" : schedule.Status;
            if (status != "Submitted")
            {
                throw new BusinessException("لا يمكن الرفض إلا لجدول مُرسل للاعتماد (الحالة الحالية: " + StatusAr(status) + ").");
            }
            reason = reason.Trim();
            int? userId = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            ScheduleDAL.SetScheduleRejected(schedule.ScheduleId, userId, reason);
            ScheduleDAL.InsertApproval(schedule.ScheduleId, "Rejected", userId, reason);
            ScheduleDAL.SetLock(year, month, false, userId, reason);
            AuditBLL.Log("Schedule.Reject", "MonthlySchedules", year + "-" + month, status, "Rejected, Reason=" + reason);
        }

        /// <summary>Reads the approval state of a month for UI display (no permission gate).</summary>
        public static ScheduleStatusView ScheduleStatus(int year, int month)
        {
            ValidatePeriod(year, month);
            ScheduleStatusView view = new ScheduleStatusView();
            MonthlySchedule schedule = ScheduleDAL.GetSchedule(year, month);
            MonthlyShiftLock lockRow = ScheduleDAL.GetLock(year, month);
            view.IsLocked = lockRow != null && lockRow.IsLocked.GetValueOrDefault();
            view.Status = schedule == null ? "Draft" : (schedule.Status == null ? "Draft" : schedule.Status);
            if (view.Status == "Submitted") { view.StatusAr = "مُرسل للاعتماد"; }
            else if (view.Status == "Approved") { view.StatusAr = "معتمد"; }
            else if (view.Status == "Rejected") { view.StatusAr = "مرفوض — بانتظار التعديل"; }
            else { view.StatusAr = "مسودة"; }
            view.SubmittedAt = schedule == null ? null : schedule.SubmittedAt;
            view.SubmittedByName = UserName(schedule == null ? null : schedule.SubmittedBy);
            view.ApprovedAt = schedule == null ? null : schedule.ApprovedAt;
            view.ApprovedByName = UserName(schedule == null ? null : schedule.ApprovedBy);
            view.RejectReason = schedule == null ? null : schedule.RejectReason;
            return view;
        }

        /// <summary>Resolves a user id to a display name (falls back to the raw id text).</summary>
        private static string UserName(int? userId)
        {
            if (userId == null) { return null; }
            List<UserView> users = UserBLL.ListUsers();
            foreach (UserView user in users)
            {
                if (user.UserId == userId.Value)
                {
                    return string.IsNullOrWhiteSpace(user.FullName) ? user.Username : user.FullName;
                }
            }
            return "مستخدم #" + userId.Value;
        }

        /// <summary>Arabic label for a raw schedule status value.</summary>
        private static string StatusAr(string status)
        {
            if (status == "Submitted") { return "مُرسل للاعتماد"; }
            if (status == "Approved") { return "معتمد"; }
            if (status == "Rejected") { return "مرفوض"; }
            return "مسودة";
        }
    }
}
