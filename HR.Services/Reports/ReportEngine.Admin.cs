using System;
using System.Collections.Generic;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

namespace HR.Services
{
    /// <summary>Administrative reports of ReportEngine (partial): devices,
    /// users, login history, audit trail and employee history.</summary>
    public static partial class ReportEngine
    {
        /// <summary>جرد أجهزة البصمة: الحالة، آخر مزامنة، آخر استجابة.</summary>
        public static ReportData DeviceInventory()
        {
            Guard("Reports.View");
            List<Device> rows = DeviceDAL.GetAll(true);
            ReportData report = new ReportData();
            report.Title = "جرد أجهزة البصمة";
            report.PeriodText = "عدد الأجهزة: " + rows.Count;
            report.AddColumn("DeviceName", "الجهاز", 130);
            report.AddColumn("IpAddress", "عنوان IP", 90);
            report.AddColumn("Port", "المنفذ", 55);
            report.AddColumn("SerialNumber", "الرقم التسلسلي", 110);
            report.AddColumn("Location", "الموقع", 110);
            report.AddColumn("Active", "نشط", 55);
            report.AddColumn("LastSync", "آخر مزامنة", 130);
            report.AddColumn("LastStatus", "آخر حالة", 90);

            foreach (Device row in rows)
            {
                report.AddRow(row.DeviceName, row.IpAddress,
                    row.Port == null ? "" : row.Port.Value.ToString(),
                    row.SerialNumber, row.Location,
                    row.IsActive == true ? "نعم" : "لا",
                    row.LastSync == null ? "" : row.LastSync.Value.ToString("yyyy-MM-dd HH:mm"),
                    row.LastStatus ?? "");
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0, "عدد الأجهزة:", rows.Count.ToString());
            return report;
        }

        /// <summary>المستخدمون والأدوار — قائمة إدارِية (بدون أي كلمات مرور).</summary>
        public static ReportData UsersReport()
        {
            Guard("Reports.View");
            Guard("Users.Manage");
            List<UserView> rows = UserDAL.ListUsers();
            ReportData report = new ReportData();
            report.Title = "المستخدمون والأدوار";
            report.PeriodText = "عدد المستخدمين: " + rows.Count;
            report.AddColumn("Username", "اسم المستخدم", 100);
            report.AddColumn("FullName", "الاسم الكامل", 150);
            report.AddColumn("RoleName", "الدور", 110);
            report.AddColumn("DeptName", "القسم", 110);
            report.AddColumn("Disabled", "معطّل", 55);
            report.AddColumn("Locked", "مقفول", 55);
            report.AddColumn("FailedLogins", "محاولات فاشلة", 80);
            report.AddColumn("LastLogin", "آخر دخول", 130);

            foreach (UserView row in rows)
            {
                report.AddRow(row.Username, row.FullName, row.RoleName, row.DeptName,
                    row.IsDisabled == true ? "نعم" : "لا",
                    row.IsLocked == true ? "نعم" : "لا",
                    row.FailedLogins == null ? "" : row.FailedLogins.Value.ToString(),
                    row.LastLogin == null ? "" : row.LastLogin.Value.ToString("yyyy-MM-dd HH:mm"));
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0, "عدد المستخدمين:", rows.Count.ToString());
            return report;
        }

        /// <summary>سجل محاولات الدخول — آخر 500 محاولة (ناجحة وفاشلة).</summary>
        public static ReportData LoginHistoryReport(int maxRows)
        {
            Guard("Reports.View");
            Guard("Users.Manage");
            List<LoginHistory> rows = UserDAL.SearchLoginHistory(null, maxRows);
            ReportData report = new ReportData();
            report.Title = "سجل محاولات الدخول";
            report.PeriodText = "آخر " + maxRows + " محاولة";
            report.AddColumn("AttemptTime", "الوقت", 130);
            report.AddColumn("UserId", "معرّف المستخدم", 80);
            report.AddColumn("Success", "النتيجة", 70);
            report.AddColumn("MachineName", "الجهاز", 110);
            report.AddColumn("IpAddress", "عنوان IP", 90);

            long failed = 0;
            foreach (LoginHistory row in rows)
            {
                bool success = row.Success == true;
                if (!success)
                {
                    failed++;
                }
                report.AddRow(row.AttemptTime == null ? "" : row.AttemptTime.Value.ToString("yyyy-MM-dd HH:mm:ss"),
                    row.UserId == null ? "" : row.UserId.Value.ToString(),
                    success ? "ناجح" : "فاشل", row.MachineName, row.IpAddress);
            }
            List<string> totals = EmptyTotals(report);
            totals[0] = "الإجماليات — عدد المحاولات: " + rows.Count;
            totals[2] = "فاشلة: " + failed;
            report.TotalsRow = totals;
            return report;
        }

        /// <summary>سجل العمليات (التدقيق) — ينطبق عليه صلاحية إدارِية قبل الاستدعاء.</summary>
        public static ReportData AuditTrail(DateTime fromDate, DateTime toDate)
        {
            Guard("Reports.View");
            Guard("Audit.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<AuditLog> rows = AuditDAL.Search(null, null, fromDate, toDate, 2000);
            ReportData report = new ReportData();
            report.Title = "سجل العمليات (التدقيق)";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd") + " (حد 2000 سجل)";
            report.AddColumn("ActionTime", "الوقت", 130);
            report.AddColumn("Username", "المستخدم", 100);
            report.AddColumn("ActionName", "العملية", 110);
            report.AddColumn("TableName", "الجدول", 100);
            report.AddColumn("RecordId", "المعرّف", 60);
            report.AddColumn("Changes", "التغيير", 220);
            report.AddColumn("MachineName", "الجهاز", 100);

            foreach (AuditLog row in rows)
            {
                string changes = "";
                if (!string.IsNullOrEmpty(row.OldValue))
                {
                    changes += "قبل: " + row.OldValue;
                }
                if (!string.IsNullOrEmpty(row.NewValue))
                {
                    changes += (changes.Length > 0 ? "  |  " : "") + "بعد: " + row.NewValue;
                }
                report.AddRow(row.ActionTime == null ? "" : row.ActionTime.Value.ToString("yyyy-MM-dd HH:mm:ss"),
                    row.Username, row.ActionName, row.TableName, row.RecordId, changes, row.MachineName);
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0, "عدد العمليات:", rows.Count.ToString());
            return report;
        }

        /// <summary>سجل تغييرات الموظف — يتطلب تحديد موظف (فلتر الموظف في شريط التقرير).</summary>
        public static ReportData EmployeeHistoryReport(DateTime fromDate, DateTime toDate, int employeeId)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<EmployeeHistory> rows = EmployeeHistoryDAL.GetForEmployee(employeeId, 1000);
            ReportData report = new ReportData();
            report.Title = "سجل تغييرات الموظف";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("ChangeDate", "وقت التغيير", 130);
            report.AddColumn("ChangeType", "نوع التغيير", 80);
            report.AddColumn("FieldName", "الحقل", 110);
            report.AddColumn("OldValue", "القيمة السابقة", 140);
            report.AddColumn("NewValue", "القيمة الجديدة", 140);
            report.AddColumn("ChangedBy", "بواسطة", 70);

            foreach (EmployeeHistory row in rows)
            {
                if (row.ChangeDate != null &&
                    (row.ChangeDate.Value.Date < fromDate.AddDays(-1) || row.ChangeDate.Value.Date > toDate))
                {
                    continue;
                }
                report.AddRow(row.ChangeDate == null ? "" : row.ChangeDate.Value.ToString("yyyy-MM-dd HH:mm"),
                    HistoryTypeAr(row.ChangeType), row.FieldName, row.OldValue, row.NewValue,
                    row.ChangedBy == null ? "" : row.ChangedBy.Value.ToString());
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0, "عدد التغييرات:", rows.Count.ToString());
            return report;
        }
    }
}
