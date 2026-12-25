using System;
using System.Collections.Generic;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

namespace HR.Services
{
    /// <summary>Shared helpers of ReportEngine (partial): aggregation,
    /// formatting, parsing, lookups and Arabic status mapping.</summary>
    public static partial class ReportEngine
    {

        // ---------------- permission guards (phase-3 item SV3b, coupling N1) ----------------

        /// <summary>
        /// N1 defence-in-depth: this engine reads HR.DAL directly because HR.BLL
        /// depends on HR.Services (the reverse reference is impossible), so the
        /// BLL permission checks cannot wrap it. Every public report therefore
        /// re-checks the permission here - the same pattern as the in-BLL
        /// re-checks on sensitive operations. "Reports.View" matches the menu
        /// gate of the reports screen, so no legitimate reports user is affected.
        /// </summary>
        private static void Guard(string permissionKey)
        {
            HR.Helpers.AppContext.RequirePermission(permissionKey);
        }

        /// <summary>Passes when the session holds ANY of the keys (administrators
        /// always pass; an empty list denies - same fail-safe rule as AppContext).</summary>
        private static void GuardAny(string[] permissionKeys)
        {
            if (!HR.Helpers.AppContext.HasAnyPermission(permissionKeys))
            {
                throw new System.Security.SecurityException(
                    "ليس لديك الصلاحية لتنفيذ هذه العملية.");
            }
        }
        // ---------------- helpers ----------------

        /// <summary>Aggregation accumulator for summary reports.</summary>
        private class DailyTotals
        {
            public int ScheduledDays;
            public int PresentDays;
            public int AbsentDays;
            public int LateCount;
            public int LateMinutes;
            public int EarlyCount;
            public int EarlyMinutes;
            public int MissingPunch;
            public int LeaveDays;
            public long WorkedMinutes;
            public long OvertimeMinutes;
        }

        private static DailyTotals Summarize(List<AttendanceView> rows)
        {
            DailyTotals totals = new DailyTotals();
            foreach (AttendanceView row in rows)
            {
                string status = row.Status ?? "";
                if (status != "WeeklyRest" && status != "Holiday")
                {
                    totals.ScheduledDays++;
                }
                if (status == "Present" || status == "Late" || status == "EarlyLeave" || status == "Mission")
                {
                    totals.PresentDays++;
                }
                else if (status == "Absent")
                {
                    totals.AbsentDays++;
                }
                else if (status == "Leave")
                {
                    totals.LeaveDays++;
                }
                else if (status == "MissingPunch")
                {
                    totals.MissingPunch++;
                }
                if ((row.LateMinutes ?? 0) > 0)
                {
                    totals.LateCount++;
                    totals.LateMinutes += row.LateMinutes.Value;
                }
                if ((row.EarlyLeaveMinutes ?? 0) > 0)
                {
                    totals.EarlyCount++;
                    totals.EarlyMinutes += row.EarlyLeaveMinutes.Value;
                }
                totals.WorkedMinutes += row.MinutesWorked ?? 0;
                totals.OvertimeMinutes += row.OvertimeMin ?? 0;
            }
            return totals;
        }

        /// <summary>Builds the shared totals row aligned with the columns list.</summary>
        private static List<string> TotalRow(ReportData report, int recordCount,
            long workedMinutes, long overtimeMinutes, string label, string value)
        {
            List<string> totals = new List<string>();
            for (int i = 0; i < report.Columns.Count; i++)
            {
                totals.Add(string.Empty);
            }
            totals[0] = "الإجماليات — عدد السجلات: " + recordCount;
            int labelIndex = report.Columns.Count >= 5 ? report.Columns.Count - 2 : 1;
            totals[labelIndex] = label;
            totals[report.Columns.Count - 1] = value;
            return totals;
        }

        private static int IndexOfColumn(ReportData report, string name)
        {
            for (int i = 0; i < report.Columns.Count; i++)
            {
                if (report.Columns[i].Name == name)
                {
                    return i;
                }
            }
            return 0;
        }

        private static void NormalizeRange(ref DateTime fromDate, ref DateTime toDate)
        {
            if (fromDate > toDate)
            {
                DateTime swap = fromDate;
                fromDate = toDate;
                toDate = swap;
            }
        }

        private static string EmptyToNull(string value)
        {
            return string.IsNullOrEmpty(value) ? null : value;
        }

        private static string FormatMinuteValue(int? minutes)
        {
            if (minutes == null || minutes.Value <= 0)
            {
                return "";
            }
            return minutes.Value.ToString();
        }

        /// <summary>Formats minutes as H:mm (same style the UI uses).</summary>
        public static string FormatMinutes(int? minutes)
        {
            if (minutes == null || minutes.Value <= 0)
            {
                return "0:00";
            }
            return (minutes.Value / 60) + ":" + (minutes.Value % 60).ToString("00");
        }

        private static string OvertimeBllFormat(long? minutes)
        {
            if (minutes == null || minutes <= 0)
            {
                return "0:00";
            }
            return (minutes.Value / 60) + ":" + (minutes.Value % 60).ToString("00");
        }

        private static int ParseInt(string value)
        {
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : 0;
        }

        private static int ParseHm(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return 0;
            }
            int separator = value.IndexOf(':');
            if (separator < 0)
            {
                return ParseInt(value);
            }
            return ParseInt(value.Substring(0, separator)) * 60 + ParseInt(value.Substring(separator + 1));
        }

        private static Dictionary<int, string> LookupNames(LookupTable table)
        {
            Dictionary<int, string> names = new Dictionary<int, string>();
            foreach (LookupRow row in LookupDAL.GetLookupRows(table, true))
            {
                names[row.Id] = row.Name;
            }
            return names;
        }

        private static string LookupValue(Dictionary<int, string> names, int? id)
        {
            if (id == null || !names.ContainsKey(id.Value))
            {
                return "";
            }
            return names[id.Value];
        }

        /// <summary>Empty totals row aligned with current columns.</summary>
        private static List<string> EmptyTotals(ReportData report)
        {
            List<string> totals = new List<string>();
            for (int i = 0; i < report.Columns.Count; i++)
            {
                totals.Add(string.Empty);
            }
            return totals;
        }

        /// <summary>Wide employee filter (all, including archived) for group reports.</summary>
        private static EmployeeSearchFilter BuildWideFilter()
        {
            EmployeeSearchFilter filter = new EmployeeSearchFilter();
            filter.IncludeArchived = true;
            filter.PageSize = MaxRows;
            return filter;
        }

        /// <summary>Arabic label for engine exception types (mirrors AttendanceExceptionBLL).</summary>
        private static string ExceptionTypeAr(string excType)
        {
            if (excType == "BadShift") { return "وردية غير محددة"; }
            if (excType == "Absent") { return "غياب"; }
            if (excType == "MissingPunch") { return "بصمة ناقصة"; }
            if (excType == "ExtraPunch") { return "بصمة زائدة"; }
            if (excType == "Late") { return "تأخير (دقائق)"; }
            if (excType == "EarlyLeave") { return "انصراف مبكر (دقائق)"; }
            if (excType == "OverContinuous") { return "تجاوز ساعات متواصلة"; }
            return excType ?? "";
        }

        /// <summary>Arabic label for adjustment request statuses.</summary>
        private static string AdjustmentStatusAr(string status)
        {
            if (status == "Approved") { return "مطبقّ"; }
            if (status == "Rejected") { return "مرفوض"; }
            if (status == "Pending") { return "معلّق"; }
            return status ?? "";
        }

        /// <summary>Arabic label for monthly schedule statuses.</summary>
        private static string ScheduleStatusAr(string status)
        {
            if (status == "Draft") { return "مسودة"; }
            if (status == "Approved") { return "معتمد"; }
            if (status == "Locked") { return "مقفول"; }
            return status ?? "";
        }

        /// <summary>Arabic label for employee-history change types.</summary>
        private static string HistoryTypeAr(string changeType)
        {
            if (changeType == "StatusChange") { return "تغيير حالة"; }
            if (changeType == "Archive") { return "أرشفة"; }
            return changeType ?? "";
        }

        /// <summary>Arabic label for attendance day statuses.</summary>
        public static string StatusAr(string status)
        {
            if (status == "Present") { return "حاضر"; }
            if (status == "Late") { return "متأخر"; }
            if (status == "EarlyLeave") { return "انصراف مبكر"; }
            if (status == "Absent") { return "غائب"; }
            if (status == "MissingPunch") { return "بصمة ناقصة"; }
            if (status == "Leave") { return "إجازة"; }
            if (status == "Mission") { return "مأمورية"; }
            if (status == "Holiday") { return "عطلة رسمية"; }
            if (status == "WeeklyRest") { return "راحة أسبوعية"; }
            return status;
        }

        /// <summary>Arabic label for request statuses (leaves + missions).</summary>
        public static string LeaveStatusAr(string status)
        {
            if (status == "Approved") { return "معتمد"; }
            if (status == "Rejected") { return "مرفوض"; }
            if (status == "Pending") { return "معلّق"; }
            return status;
        }

        /// <summary>Arabic label for overtime statuses.</summary>
        public static string OvertimeStatusAr(string status)
        {
            return LeaveStatusAr(status);
        }

        /// <summary>Arabic label for penalty type codes (rule 17 wording).</summary>
        public static string OvertimeTypeName(string typeCode)
        {
            if (typeCode == "Warning") { return "إنذار"; }
            if (typeCode == "Deduction") { return "خصم"; }
            if (typeCode == "Penalty") { return "جزاء"; }
            if (typeCode == "Absence") { return "غياب"; }
            if (typeCode == "Violation") { return "مخالفة"; }
            return typeCode ?? "";
        }
    }
}
