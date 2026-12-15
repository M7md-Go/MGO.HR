using System;
using System.Collections.Generic;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

namespace HR.Services
{
    /// <summary>HR-related reports of ReportEngine (partial): leaves, missions,
    /// penalties, overtime, balances and their summaries.</summary>
    public static partial class ReportEngine
    {
        // ---------------- leaves / missions / penalties / overtime ----------------

        /// <summary>تقرير الإجازات (rule 19).</summary>
        public static ReportData Leaves(DateTime fromDate, DateTime toDate, string status, int? employeeId)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<LeaveRequestView> rows = LeaveDAL.SearchRequests(EmptyToNull(status), employeeId,
                fromDate, toDate, MaxRows);
            ReportData report = new ReportData();
            report.Title = "تقرير الإجازات";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("TypeName", "نوع الإجازة", 100);
            report.AddColumn("StartDate", "من", 85);
            report.AddColumn("EndDate", "إلى", 85);
            report.AddColumn("DaysCount", "الأيام", 55);
            report.AddColumn("Status", "الحالة", 70);
            report.AddColumn("ApprovedBy", "المُعتمِد", 70);
            report.AddColumn("Reason", "السبب", 150);

            decimal totalDays = 0m;
            foreach (LeaveRequestView row in rows)
            {
                report.AddRow(row.EmployeeCode, row.EmployeeName, row.TypeName,
                    row.StartDate == null ? "" : row.StartDate.Value.ToString("yyyy-MM-dd"),
                    row.EndDate == null ? "" : row.EndDate.Value.ToString("yyyy-MM-dd"),
                    row.DaysCount == null ? "" : row.DaysCount.Value.ToString(),
                    LeaveStatusAr(row.Status), row.ApprovedBy == null ? "" : row.ApprovedBy.ToString(),
                    row.Reason);
                totalDays += row.DaysCount ?? 0;
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0,
                "مجموع الأيام:", totalDays.ToString());
            return report;
        }

        /// <summary>تقرير المأموريات (rule 19).</summary>
        public static ReportData Missions(DateTime fromDate, DateTime toDate, string status, int? employeeId)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<MissionView> rows = MissionDAL.Search(EmptyToNull(status), employeeId, fromDate, toDate, MaxRows);
            ReportData report = new ReportData();
            report.Title = "تقرير المأموريات";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("Start", "مِن", 110);
            report.AddColumn("End", "إلى", 110);
            report.AddColumn("Location", "المكان", 120);
            report.AddColumn("Purpose", "السبب", 150);
            report.AddColumn("IsExemptAtt", "إعفاء حضور", 70);
            report.AddColumn("Status", "الحالة", 70);

            foreach (MissionView row in rows)
            {
                report.AddRow(row.EmployeeCode, row.EmployeeName,
                    (row.StartDate == null ? "" : row.StartDate.Value.ToString("yyyy-MM-dd")) +
                        (string.IsNullOrEmpty(row.StartTime) ? "" : " " + row.StartTime),
                    (row.EndDate == null ? "" : row.EndDate.Value.ToString("yyyy-MM-dd")) +
                        (string.IsNullOrEmpty(row.EndTime) ? "" : " " + row.EndTime),
                    row.Location, row.Purpose,
                    row.IsExemptAtt == true ? "نعم" : "لا",
                    LeaveStatusAr(row.Status));
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0, "عدد المأموريات:", rows.Count.ToString());
            return report;
        }

        /// <summary>تقرير الجزاءات (rule 19).</summary>
        public static ReportData Penalties(DateTime fromDate, DateTime toDate, string typeCode, int? employeeId)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<PenaltyView> rows = PenaltyDAL.Search(employeeId, fromDate, toDate, EmptyToNull(typeCode), MaxRows);
            ReportData report = new ReportData();
            report.Title = "تقرير الجزاءات";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("AttDate", "تاريخ المخالفة", 85);
            report.AddColumn("PenaltyDate", "تاريخ الجزاء", 85);
            report.AddColumn("TypeName", "النوع", 70);
            report.AddColumn("Amount", "القيمة", 75);
            report.AddColumn("Reason", "السبب", 160);
            report.AddColumn("IssuedBy", "سجّله", 60);

            decimal totalAmount = 0;
            foreach (PenaltyView row in rows)
            {
                report.AddRow(row.EmployeeCode, row.EmployeeName,
                    row.AttDate == null ? "" : row.AttDate.Value.ToString("yyyy-MM-dd"),
                    row.PenaltyDate == null ? "" : row.PenaltyDate.Value.ToString("yyyy-MM-dd"),
                    OvertimeTypeName(row.TypeCode),
                    row.Amount == null ? "-" : row.Amount.Value.ToString("N2"),
                    row.Reason,
                    row.IssuedBy == null ? "" : row.IssuedBy.ToString());
                totalAmount += row.Amount ?? 0;
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0,
                "إجمالي القيم:", totalAmount.ToString("N2"));
            return report;
        }

        /// <summary>تقرير الساعات الإضافية (rule 19).</summary>
        public static ReportData Overtime(DateTime fromDate, DateTime toDate, string status, int? employeeId)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<OvertimeView> rows = OvertimeDAL.Search(fromDate, toDate, employeeId, EmptyToNull(status), MaxRows);
            ReportData report = new ReportData();
            report.Title = "تقرير الساعات الإضافية";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("OtDate", "التاريخ", 85);
            report.AddColumn("ActualMinutes", "الفعلي (د)", 75);
            report.AddColumn("EffectiveMinutes", "المحتساب (د)", 80);
            report.AddColumn("EffectiveH", "المحتساب H:mm", 75);
            report.AddColumn("Rate", "المعامل", 60);
            report.AddColumn("Source", "المصدر", 55);
            report.AddColumn("Status", "الحالة", 70);

            long totalEffective = 0;
            foreach (OvertimeView row in rows)
            {
                report.AddRow(row.EmployeeCode, row.EmployeeName,
                    row.OtDate == null ? "" : row.OtDate.Value.ToString("yyyy-MM-dd"),
                    row.ActualMinutes == null ? "" : row.ActualMinutes.Value.ToString(),
                    row.EffectiveMinutes == null ? "" : row.EffectiveMinutes.Value.ToString(),
                    HR.Services.ReportEngine.FormatMinutes(row.EffectiveMinutes),
                    row.Rate == null ? "" : row.Rate.Value.ToString("0.0#"),
                    row.Source, OvertimeStatusAr(row.Status));
                totalEffective += row.EffectiveMinutes ?? 0;
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, totalEffective,
                "مجموع المحتساب:", FormatMinutes((int)totalEffective));
            return report;
        }

        // ---------------- fingerprint / employees ----------------

        /// <summary>تقرير البصمة الخام (rule 19).</summary>
        public static ReportData RawFingerprint(DateTime fromTime, DateTime toTime,
            int? deviceId, int? employeeId)
        {
            Guard("Reports.View");
            GuardAny(new string[] { "Devices.Manage", "Fingerprint.Download", "Fingerprint.ReadUsers" });
            NormalizeRange(ref fromTime, ref toTime);
            List<FingerprintLogView> rows = FingerprintDAL.SearchLogs(
                deviceId == 0 ? (int?)null : deviceId, employeeId, fromTime, toTime, MaxRows);
            ReportData report = new ReportData();
            report.Title = "تقرير البصمة الخام";
            report.PeriodText = "الفترة: " + fromTime.ToString("yyyy-MM-dd") + " → " + toTime.ToString("yyyy-MM-dd");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("DeviceName", "الجهاز", 110);
            report.AddColumn("LogTime", "وقت البصمة", 130);
            report.AddColumn("Direction", "الاتجاه", 70);
            report.AddColumn("EmpDevCode", "كود الجهاز", 70);

            foreach (FingerprintLogView row in rows)
            {
                report.AddRow(row.EmployeeCode, row.EmployeeName, row.DeviceName,
                    row.LogTime == null ? "" : row.LogTime.Value.ToString("yyyy-MM-dd HH:mm:ss"),
                    row.InOutFlag == 1 ? "خروج" : (row.InOutFlag == 0 ? "دخول" : ""),
                    row.EmpDevCode);
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0, "عدد السجلات:", rows.Count.ToString());
            return report;
        }

        /// <summary>تقرير الموظفين (rule 19).</summary>
        public static ReportData EmployeeDirectory(bool includeArchived)
        {
            Guard("Reports.View");
            EmployeeSearchFilter filter = new EmployeeSearchFilter();
            filter.IncludeArchived = includeArchived;
            filter.PageSize = MaxRows;
            List<Employee> rows = EmployeeDAL.Search(filter);
            Dictionary<int, string> departments = LookupNames(LookupTable.Departments);
            Dictionary<int, string> sections = LookupNames(LookupTable.Sections);
            Dictionary<int, string> jobTitles = LookupNames(LookupTable.JobTitles);
            ReportData report = new ReportData();
            report.Title = "تقرير الموظفين";
            report.PeriodText = "عدد الموظفين: " + rows.Count;
            report.AddColumn("EmployeeCode", "الكود", 70);
            report.AddColumn("FullNameAr", "الاسم بالعربية", 160);
            report.AddColumn("FullNameEn", "الاسم بالإنجليزية", 160);
            report.AddColumn("Gender", "الجنس", 55);
            report.AddColumn("Department", "القسم", 110);
            report.AddColumn("Section", "القطاع", 110);
            report.AddColumn("JobTitle", "المسمى الوظيفي", 110);
            report.AddColumn("HireDate", "تاريخ التعيين", 85);
            report.AddColumn("Phone", "الهاتف", 90);
            report.AddColumn("Status", "الحالة", 65);

            foreach (Employee row in rows)
            {
                report.AddRow(row.EmployeeCode, row.FullNameAr, row.FullNameEn, row.Gender,
                    LookupValue(departments, row.DepartmentId),
                    LookupValue(sections, row.SectionId),
                    LookupValue(jobTitles, row.JobTitleId),
                    row.HireDate == null ? "" : row.HireDate.Value.ToString("yyyy-MM-dd"),
                    row.Phone,
                    string.Equals(row.Status, "Active", StringComparison.Ordinal) ? "نشط" : "موقوف");
            }
            return report;
        }

        // ---------------- expanded reports (v1.3.2) ----------------

        /// <summary>أرصدة الإجازات — سجل الأرصدة لسنة رصيد عبر كل الموظفين (تصفية اختيارية بموظف).</summary>
        public static ReportData LeaveBalances(int balanceYear, int? employeeId)
        {
            Guard("Reports.View");
            List<LeaveBalanceLedgerView> rows = LeaveDAL.BrowseBalances(balanceYear, null);
            ReportData report = new ReportData();
            report.Title = "أرصدة الإجازات";
            report.PeriodText = "سنة الرصيد: " + balanceYear;
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("TypeName", "نوع الإجازة", 130);
            report.AddColumn("YearVal", "السنة", 55);
            report.AddColumn("QuotaDays", "الرصيد", 60);
            report.AddColumn("UsedDays", "المستهلك", 60);
            report.AddColumn("Remaining", "المتبقي", 60);

            decimal totalQuota = 0m;
            decimal totalUsed = 0m;
            decimal totalRemaining = 0m;
            int visible = 0;
            foreach (LeaveBalanceLedgerView row in rows)
            {
                if (employeeId != null && (row.EmployeeId == null || row.EmployeeId.Value != employeeId.Value))
                {
                    continue;
                }
                report.AddRow(row.EmployeeCode, row.EmployeeName,
                    row.TypeName ?? "",
                    row.YearVal == null ? "" : row.YearVal.Value.ToString(),
                    (row.QuotaDays ?? 0).ToString(), (row.UsedDays ?? 0).ToString(),
                    (row.Remaining ?? 0).ToString());
                totalQuota += row.QuotaDays ?? 0m;
                totalUsed += row.UsedDays ?? 0m;
                totalRemaining += row.Remaining ?? 0m;
                visible++;
            }
            List<string> totals = EmptyTotals(report);
            totals[0] = "الإجماليات — عدد السجلات: " + visible;
            totals[4] = totalQuota.ToString();
            totals[5] = totalUsed.ToString();
            totals[6] = totalRemaining.ToString();
            report.TotalsRow = totals;
            return report;
        }

        /// <summary>ملخص الإجازات حسب النوع — تجميع الطلبات المعتمدة داخل نطاق زمني (نافذة السنة المالية).</summary>
        public static ReportData LeaveSummaryByType(DateTime fromDate, DateTime toDate)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<LeaveRequestView> rows = LeaveDAL.SearchRequests("Approved", null, fromDate, toDate, MaxRows);
            List<string> typeOrder = new List<string>();
            Dictionary<string, int> typeCount = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, decimal> typeDays = new Dictionary<string, decimal>(StringComparer.Ordinal);
            Dictionary<string, HashSet<int>> typeEmployees =
                new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
            foreach (LeaveRequestView row in rows)
            {
                string type = string.IsNullOrEmpty(row.TypeName) ? "غير محدد" : row.TypeName;
                if (!typeCount.ContainsKey(type))
                {
                    typeOrder.Add(type);
                    typeCount[type] = 0;
                    typeDays[type] = 0m;
                    typeEmployees[type] = new HashSet<int>();
                }
                typeCount[type] += 1;
                typeDays[type] += row.DaysCount ?? 0;
                if (row.EmployeeId != null)
                {
                    typeEmployees[type].Add(row.EmployeeId.Value);
                }
            }

            ReportData report = new ReportData();
            report.Title = "ملخص الإجازات حسب النوع";
            report.PeriodText = "السنة المالية: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("TypeName", "نوع الإجازة", 150);
            report.AddColumn("Requests", "عدد الطلبات", 80);
            report.AddColumn("Days", "إجمالي الأيام", 80);
            report.AddColumn("Employees", "عدد الموظفين", 80);

            long totalRequests = 0;
            decimal totalDays = 0m;
            foreach (string type in typeOrder)
            {
                report.AddRow(type, typeCount[type].ToString(), typeDays[type].ToString(),
                    typeEmployees[type].Count.ToString());
                totalRequests += typeCount[type];
                totalDays += typeDays[type];
            }
            List<string> totals = EmptyTotals(report);
            totals[0] = "الإجماليات — عدد الأنواع: " + typeOrder.Count;
            totals[1] = totalRequests.ToString();
            totals[2] = totalDays.ToString();
            report.TotalsRow = totals;
            return report;
        }

        /// <summary>ملخص الساعات الإضافية لكل موظف لشهر محدد.</summary>
        public static ReportData OvertimeSummary(int year, int month)
        {
            Guard("Reports.View");
            DateTime fromDate = new DateTime(year, month, 1);
            DateTime toDate = fromDate.AddMonths(1).AddDays(-1);
            List<OvertimeView> rows = OvertimeDAL.Search(fromDate, toDate, null, null, MaxRows);
            List<int> employeeOrder = new List<int>();
            Dictionary<int, string> codes = new Dictionary<int, string>();
            Dictionary<int, string> names = new Dictionary<int, string>();
            Dictionary<int, int> employeeCount = new Dictionary<int, int>();
            Dictionary<int, long> employeeActual = new Dictionary<int, long>();
            Dictionary<int, long> employeeEffective = new Dictionary<int, long>();
            foreach (OvertimeView row in rows)
            {
                if (row.EmployeeId == null)
                {
                    continue;
                }
                int empId = row.EmployeeId.Value;
                if (!employeeCount.ContainsKey(empId))
                {
                    employeeOrder.Add(empId);
                    codes[empId] = row.EmployeeCode ?? "";
                    names[empId] = row.EmployeeName ?? "";
                    employeeCount[empId] = 0;
                    employeeActual[empId] = 0;
                    employeeEffective[empId] = 0;
                }
                employeeCount[empId] += 1;
                employeeActual[empId] += row.ActualMinutes ?? 0;
                employeeEffective[empId] += row.EffectiveMinutes ?? 0;
            }

            ReportData report = new ReportData();
            report.Title = "ملخص الساعات الإضافية لكل موظف";
            report.PeriodText = "الشهر: " + year + "-" + month.ToString("00");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("Count", "عدد المرّات", 70);
            report.AddColumn("Actual", "فعلي (د)", 70);
            report.AddColumn("Effective", "محتسب (د)", 70);
            report.AddColumn("EffectiveH", "محتسب H:mm", 80);

            long totalCount = 0;
            long totalActual = 0;
            long totalEffective = 0;
            foreach (int empId in employeeOrder)
            {
                report.AddRow(codes[empId], names[empId], employeeCount[empId].ToString(),
                    employeeActual[empId].ToString(), employeeEffective[empId].ToString(),
                    FormatMinutes((int)employeeEffective[empId]));
                totalCount += employeeCount[empId];
                totalActual += employeeActual[empId];
                totalEffective += employeeEffective[empId];
            }
            List<string> totals = EmptyTotals(report);
            totals[0] = "الإجماليات — عدد الموظفين: " + employeeOrder.Count;
            totals[2] = totalCount.ToString();
            totals[3] = totalActual.ToString();
            totals[4] = totalEffective.ToString();
            totals[5] = FormatMinutes((int)totalEffective);
            report.TotalsRow = totals;
            return report;
        }

        /// <summary>تفاصيل الغياب — سجلات الحضور بحالة "غائب" داخل نطاق زمني مع فلاتر القسم والموظف.</summary>
        public static ReportData Absences(DateTime fromDate, DateTime toDate,
            int? departmentId, int? employeeId)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<AttendanceView> rows = AttendanceDAL.Browse(fromDate, toDate, employeeId,
                departmentId == 0 ? (int?)null : departmentId, MaxRows);
            ReportData report = new ReportData();
            report.Title = "تفاصيل الغياب";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("DepartmentName", "القسم", 120);
            report.AddColumn("AttDate", "التاريخ", 85);
            report.AddColumn("ShiftCode", "الوردية", 60);
            report.AddColumn("Status", "الحالة", 80);

            foreach (AttendanceView row in rows)
            {
                if (!string.Equals(row.Status, "Absent", StringComparison.Ordinal))
                {
                    continue;
                }
                report.AddRow(row.EmployeeCode, row.EmployeeName, row.DepartmentName,
                    row.AttDate == null ? "" : row.AttDate.Value.ToString("yyyy-MM-dd"),
                    row.ShiftCode, StatusAr(row.Status));
            }
            report.TotalsRow = TotalRow(report, report.Rows.Count, 0, 0, "أيام الغياب:", report.Rows.Count.ToString());
            return report;
        }

        /// <summary>استثناءات الحضور — مخرجات محرك الحضور والتصحيحات اليدوية داخل نطاق زمني.</summary>
        public static ReportData AttendanceExceptions(DateTime fromDate, DateTime toDate, int? employeeId)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<AttendanceExceptionView> rows = AttendanceExceptionDAL.Browse(employeeId, fromDate, toDate, null, MaxRows);
            ReportData report = new ReportData();
            report.Title = "استثناءات الحضور";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("AttDate", "التاريخ", 85);
            report.AddColumn("ExcType", "نوع الاستثناء", 110);
            report.AddColumn("ExcValue", "القيمة (د)", 70);
            report.AddColumn("Source", "المصدر", 70);

            foreach (AttendanceExceptionView row in rows)
            {
                report.AddRow(row.EmployeeCode, row.EmployeeName,
                    row.AttDate == null ? "" : row.AttDate.Value.ToString("yyyy-MM-dd"),
                    ExceptionTypeAr(row.ExcType),
                    row.ExcValue == null ? "" : row.ExcValue.Value.ToString(),
                    row.IsManual ? "يدوي" : "المحرك");
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0, "عدد الاستثناءات:", rows.Count.ToString());
            return report;
        }

        /// <summary>تصحيحات الحضور اليدوية داخل نطاق زمني مع فلتر الحالة.</summary>
        public static ReportData Adjustments(DateTime fromDate, DateTime toDate, string status, int? employeeId)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<AttendanceAdjustmentView> rows = AttendanceAdjustmentDAL.Browse(
                EmptyToNull(status), employeeId, fromDate, toDate, MaxRows);
            ReportData report = new ReportData();
            report.Title = "تصحيحات الحضور اليدوية";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 140);
            report.AddColumn("AttDate", "تاريخ الحضور", 85);
            report.AddColumn("AdjustmentType", "نوع التصحيح", 90);
            report.AddColumn("NewInTime", "القادم الجديد", 70);
            report.AddColumn("NewOutTime", "المنصرف الجديد", 70);
            report.AddColumn("NewStatus", "الحالة الجديدة", 80);
            report.AddColumn("Reason", "السبب", 140);
            report.AddColumn("Status", "حالة الطلب", 70);

            foreach (AttendanceAdjustmentView row in rows)
            {
                report.AddRow(row.EmployeeCode, row.EmployeeName,
                    row.AttDate == null ? "" : row.AttDate.Value.ToString("yyyy-MM-dd"),
                    string.Equals(row.AdjustmentType, "Time", StringComparison.Ordinal) ? "تعديل أوقات البصمات" : "تغيير الحالة",
                    row.NewInTime ?? "", row.NewOutTime ?? "",
                    StatusAr(row.NewStatus), row.Reason, AdjustmentStatusAr(row.Status));
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0, "عدد التصحيحات:", rows.Count.ToString());
            return report;
        }

        /// <summary>العطل الرسمية لسنة التقويم المختارة (تشمل المتكررة سنويًا).</summary>
        public static ReportData PublicHolidays(int year)
        {
            Guard("Reports.View");
            DateTime fromDate = new DateTime(year, 1, 1);
            DateTime toDate = new DateTime(year, 12, 31);
            List<PublicHoliday> rows = PublicHolidayDAL.List(fromDate, toDate);
            ReportData report = new ReportData();
            report.Title = "العطل الرسمية";
            report.PeriodText = "سنة: " + year;
            report.AddColumn("HolidayDate", "التاريخ", 110);
            report.AddColumn("HolidayName", "اسم العطلة", 180);
            report.AddColumn("DayName", "اليوم", 80);
            report.AddColumn("IsRecurring", "متكررة سنويًا", 80);

            foreach (PublicHoliday row in rows)
            {
                report.AddRow(row.IsRecurring == true
                        ? "كل سنة — " + (row.HolidayDate == null ? "" : row.HolidayDate.Value.ToString("MM-dd"))
                        : (row.HolidayDate == null ? "" : row.HolidayDate.Value.ToString("yyyy-MM-dd")),
                    row.HolidayName,
                    ArabicDates.DayName((row.HolidayDate ?? fromDate).DayOfWeek),
                    row.IsRecurring == true ? "نعم" : "لا");
            }
            report.TotalsRow = TotalRow(report, rows.Count, 0, 0, "عدد العطل:", rows.Count.ToString());
            return report;
        }

        /// <summary>توزيع الورديات في الجدول الشهري لشهر محدد — ملخص لكل موظف.</summary>
        public static ReportData SchedulesReport(int year, int month)
        {
            Guard("Reports.View");
            MonthlySchedule schedule = ScheduleDAL.GetSchedule(year, month);
            if (schedule == null)
            {
                ReportData empty = new ReportData();
                empty.Title = "توزيع الورديات الشهري";
                empty.PeriodText = "الشهر: " + year + "-" + month.ToString("00") + " — لا يوجد جدول محفوظ لهذا الشهر";
                empty.AddColumn("EmployeeCode", "كود الموظف", 70);
                return empty;
            }
            List<Employee> employees = EmployeeDAL.Search(BuildWideFilter());
            Dictionary<int, string> employeeNames = new Dictionary<int, string>();
            Dictionary<int, string> employeeCodes = new Dictionary<int, string>();
            foreach (Employee employee in employees)
            {
                employeeNames[employee.EmployeeId] = employee.FullNameAr;
                employeeCodes[employee.EmployeeId] = employee.EmployeeCode;
            }
            Dictionary<int, string> shiftNames = new Dictionary<int, string>();
            foreach (Shift shift in ShiftDAL.GetAll(false))
            {
                shiftNames[shift.ShiftId] = string.IsNullOrEmpty(shift.ShiftCode) ? shift.ShiftName : shift.ShiftCode;
            }
            List<ScheduleDetail> details = ScheduleDAL.GetDetails(schedule.ScheduleId);

            List<int> employeeOrder = new List<int>();
            Dictionary<int, Dictionary<string, int>> assignment =
                new Dictionary<int, Dictionary<string, int>>();
            foreach (ScheduleDetail detail in details)
            {
                if (detail.EmployeeId == null)
                {
                    continue;
                }
                int empId = detail.EmployeeId.Value;
                if (!assignment.ContainsKey(empId))
                {
                    employeeOrder.Add(empId);
                    assignment[empId] = new Dictionary<string, int>(StringComparer.Ordinal);
                }
                string shiftKey = detail.ShiftId == null ? "راحة"
                    : (shiftNames.ContainsKey(detail.ShiftId.Value) ? shiftNames[detail.ShiftId.Value] : "وردية " + detail.ShiftId.Value);
                if (!assignment[empId].ContainsKey(shiftKey))
                {
                    assignment[empId][shiftKey] = 0;
                }
                assignment[empId][shiftKey] += 1;
            }
            employeeOrder.Sort(delegate(int a, int b)
            {
                return string.CompareOrdinal(
                    employeeCodes.ContainsKey(a) ? employeeCodes[a] : "",
                    employeeCodes.ContainsKey(b) ? employeeCodes[b] : "");
            });

            ReportData report = new ReportData();
            report.Title = "توزيع الورديات الشهري";
            report.PeriodText = "الشهر: " + year + "-" + month.ToString("00") +
                " — حالة الجدول: " + ScheduleStatusAr(schedule.Status);
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("Breakdown", "توزيع الورديات", 260);
            report.AddColumn("AssignedDays", "أيام موزّعة", 70);

            long totalAssigned = 0;
            foreach (int empId in employeeOrder)
            {
                List<string> parts = new List<string>();
                int assignedDays = 0;
                foreach (string shiftKey in assignment[empId].Keys)
                {
                    parts.Add(shiftKey + ": " + assignment[empId][shiftKey]);
                    assignedDays += assignment[empId][shiftKey];
                }
                string breakdown = string.Join("، ", parts.ToArray());
                report.AddRow(employeeCodes.ContainsKey(empId) ? employeeCodes[empId] : "",
                    employeeNames.ContainsKey(empId) ? employeeNames[empId] : "", breakdown, assignedDays.ToString());
                totalAssigned += assignedDays;
            }
            List<string> totals = EmptyTotals(report);
            totals[0] = "الإجماليات — عدد الموظفين: " + employeeOrder.Count;
            totals[3] = totalAssigned.ToString();
            report.TotalsRow = totals;
            return report;
        }

        /// <summary>تقرير تغطية الورديات الشهرية (يوم بيوم): عاملون / راحة / غير مجدول /
        /// إجمالي الساعات. إضافة إلى مركز التقارير بقرار المالك (إضافة لا نقل) —
        /// عرض «خريطة التغطية» داخل FrmMonthlySchedule يبقى كما هو (تقرير المالك
        /// المؤجَّل M1 الذي أبقى التغطية في الشاسة). نفس مصادر SchedulesReport
        /// (جدول محفوظ فقط) ونفس قواعد الحساب الموثّقة للعرض داخل الشاسة:
        /// راحة = CategoryCode "Rest" أو ShiftCode "FR"؛ الساعات = DurationHrs ?? NormalHours ?? 8.
        /// تكرار هذاتي القاعدتين الصغيرتين موثَّّف بصدق — استخراجهما كان يلمس
        /// أثقل شاشات النظام وقرار المالك أبقى الشاسة بلا مساس.
        /// </summary>
        public static ReportData ScheduleCoverage(int year, int month)
        {
            Guard("Reports.View");
            MonthlySchedule schedule = ScheduleDAL.GetSchedule(year, month);
            ReportData report = new ReportData();
            report.Title = "تغطية الورديات الشهرية";
            if (schedule == null)
            {
                report.PeriodText = "الشهر: " + year + "-" + month.ToString("00") + " — لا يوجد جدول محفوظ لهذا الشهر";
                report.AddColumn("Day", "اليوم", 120);
                return report;
            }
            List<Employee> employees = EmployeeDAL.Search(BuildWideFilter());
            int employeeCount = employees.Count;
            Dictionary<int, Shift> shifts = new Dictionary<int, Shift>();
            foreach (Shift shift in ShiftDAL.GetAll(false))
            {
                shifts[shift.ShiftId] = shift;
            }
            Dictionary<int, Dictionary<int, int?>> assigned =
                new Dictionary<int, Dictionary<int, int?>>();
            foreach (ScheduleDetail detail in ScheduleDAL.GetDetails(schedule.ScheduleId))
            {
                if (detail.EmployeeId == null || detail.DayNumber == null)
                {
                    continue;
                }
                if (detail.DayNumber.Value < 1 || detail.DayNumber.Value > DateTime.DaysInMonth(year, month))
                {
                    continue;
                }
                if (!assigned.ContainsKey(detail.EmployeeId.Value))
                {
                    assigned[detail.EmployeeId.Value] = new Dictionary<int, int?>();
                }
                assigned[detail.EmployeeId.Value][detail.DayNumber.Value] = detail.ShiftId;
            }

            report.PeriodText = "الشهر: " + year + "-" + month.ToString("00") +
                " — حالة الجدول: " + ScheduleStatusAr(schedule.Status) +
                " — عدد الموظفين: " + employeeCount;
            report.AddColumn("Day", "اليوم", 120);
            report.AddColumn("Workers", "عاملون", 70);
            report.AddColumn("Rest", "راحة", 70);
            report.AddColumn("Unscheduled", "غير مجدول", 80);
            report.AddColumn("Hours", "إجمالي الساعات", 100);

            int target = 0;
            Dictionary<string, string> settings = SettingsDAL.GetAll(false);
            if (settings != null && settings.ContainsKey("Sch.TargetMonthlyHours"))
            {
                int parsed;
                if (int.TryParse(settings["Sch.TargetMonthlyHours"], out parsed))
                {
                    target = parsed;
                }
            }
            double monthHours = 0;
            for (int day = 1; day <= DateTime.DaysInMonth(year, month); day++)
            {
                int workers = 0;
                int rest = 0;
                int unscheduled = employeeCount;
                double dayHours = 0;
                foreach (KeyValuePair<int, Dictionary<int, int?>> pair in assigned)
                {
                    int? shiftId;
                    if (!pair.Value.TryGetValue(day, out shiftId) || shiftId == null)
                    {
                        continue;
                    }
                    Shift shift;
                    if (!shifts.TryGetValue(shiftId.Value, out shift))
                    {
                        continue;
                    }
                    unscheduled--;
                    if (IsRestShift(shift))
                    {
                        rest++;
                    }
                    else
                    {
                        workers++;
                        dayHours += EffectiveShiftHours(shift);
                    }
                }
                monthHours += dayHours;
                DateTime date = new DateTime(year, month, day);
                report.AddRow(day + " " + ArabicDates.DayName(date.DayOfWeek),
                    workers.ToString(), rest.ToString(), unscheduled.ToString(),
                    dayHours.ToString("0.#"));
            }
            List<string> totals = EmptyTotals(report);
            totals[0] = "إجمالي الشهر: " + monthHours.ToString("0.#") + " ساعة" +
                (target > 0 ? " — الهدف: " + target : "");
            totals[4] = monthHours.ToString("0.#");
            report.TotalsRow = totals;
            return report;
        }

        /// <summary>Same rest rule as the schedule screen view (CategoryCode
        /// "Rest" or the "FR" code).</summary>
        private static bool IsRestShift(Shift shift)
        {
            return string.Equals(shift.CategoryCode, "Rest", StringComparison.Ordinal) ||
                   string.Equals(shift.ShiftCode, "FR", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Same effective-hours rule as ShiftBLL.EffectiveHours
        /// (HR.BLL is not referenceable from HR.Services — the two-line rule
        /// is mirrored here and documented in the commit).</summary>
        private static double EffectiveShiftHours(Shift shift)
        {
            float hours = shift.DurationHrs ?? shift.NormalHours ?? 8f;
            return hours <= 0f ? 0.0 : (double)hours;
        }
    }
}
