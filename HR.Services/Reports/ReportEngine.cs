using System;
using System.Collections.Generic;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

namespace HR.Services
{
    /// <summary>
    /// Reporting engine (rules 19, 20): materializes every standard report
    /// into a plain ReportData (title, columns, string rows, optional totals).
    /// Read-only by design — it composes existing DAL queries only, keeping
    /// the project graph acyclic (HR.BLL already references HR.Services, so
    /// this layer must not use HR.BLL). FrmReports previews the result and
    /// ExcelWriter exports it; the two consumers stay data-agnostic.
    /// Reversed from/to periods are normalized, not rejected.
    /// </summary>
    public static partial class ReportEngine
    {
        /// <summary>Maximum rows pulled from any single DAL search.</summary>
        private const int MaxRows = 100000;

        // ---------------- attendance ----------------

        /// <summary>تقرير الحضور اليومي (rules 19) — one row per attendance day.</summary>
        public static ReportData DailyAttendance(DateTime fromDate, DateTime toDate,
            int? departmentId, int? employeeId)
        {
            Guard("Reports.View");
            NormalizeRange(ref fromDate, ref toDate);
            List<AttendanceView> rows = AttendanceDAL.Browse(fromDate, toDate, employeeId,
                departmentId == 0 ? (int?)null : departmentId, MaxRows);
            ReportData report = new ReportData();
            report.Title = "تقرير الحضور اليومي";
            report.PeriodText = "الفترة: " + fromDate.ToString("yyyy-MM-dd") + " → " + toDate.ToString("yyyy-MM-dd");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("DepartmentName", "القسم", 120);
            report.AddColumn("AttDate", "التاريخ", 85);
            report.AddColumn("ShiftCode", "الوردية", 60);
            report.AddColumn("InTime", "الحضور", 70);
            report.AddColumn("OutTime", "الانصراف", 70);
            report.AddColumn("LateMinutes", "التأخير (د)", 70);
            report.AddColumn("EarlyLeaveMinutes", "المبكر (د)", 70);
            report.AddColumn("OvertimeMin", "الإضافي (د)", 70);
            report.AddColumn("WorkedH", "ساعات العمل", 70);
            report.AddColumn("Status", "الحالة", 80);
            // Engine exceptions per day (multi-case aware) — same single source
            // as the engine screen: late + early leave, missing punch + late,
            // punches on an approved leave, late settlement / monthly-cap
            // breaches all appear in one highlighted cell.
            report.AddColumn("Exceptions", "الحالات المرفوعة", 220);
            Dictionary<string, string> exceptionSummary =
                AttendanceExceptionDAL.SummaryByDay(employeeId, fromDate, toDate, MaxRows);

            long totalWorked = 0;
            long totalOvertime = 0;
            foreach (AttendanceView row in rows)
            {
                string dayExceptions = null;
                if (row.EmployeeId != null && row.AttDate != null)
                {
                    exceptionSummary.TryGetValue(
                        row.EmployeeId.Value + "|" + row.AttDate.Value.Date.Ticks, out dayExceptions);
                }
                report.AddRow(row.EmployeeCode, row.EmployeeName, row.DepartmentName,
                    row.AttDate == null ? "" : row.AttDate.Value.ToString("yyyy-MM-dd"),
                    row.ShiftCode,
                    row.StartTime == null ? "" : row.StartTime.Value.ToString("HH:mm"),
                    row.EndTime == null ? "" : row.EndTime.Value.ToString("HH:mm"),
                    FormatMinuteValue(row.LateMinutes),
                    FormatMinuteValue(row.EarlyLeaveMinutes),
                    FormatMinuteValue(row.OvertimeMin),
                    OvertimeBllFormat(row.MinutesWorked),
                    StatusAr(row.Status),
                    dayExceptions == null ? "" : dayExceptions);
                totalWorked += row.MinutesWorked ?? 0;
                totalOvertime += row.OvertimeMin ?? 0;
            }
            report.TotalsRow = TotalRow(report, rows.Count, totalWorked, totalOvertime,
                "ساعات العمل (الإضافي):", OvertimeBllFormat((int)totalWorked) + " (" + OvertimeBllFormat((int)totalOvertime) + ")");
            return report;
        }

        /// <summary>تقرير الحضور الشهري (rules 19) — one summary row per employee.</summary>
        public static ReportData MonthlyAttendanceSummary(int year, int month, int? departmentId, int? employeeId)
        {
            Guard("Reports.View");
            DateTime fromDate = new DateTime(year, month, 1);
            DateTime toDate = fromDate.AddMonths(1).AddDays(-1);
            List<AttendanceView> rows = AttendanceDAL.Browse(fromDate, toDate, employeeId,
                departmentId == 0 ? (int?)null : departmentId, MaxRows);

            Dictionary<int, List<AttendanceView>> byEmployee = new Dictionary<int, List<AttendanceView>>();
            foreach (AttendanceView row in rows)
            {
                if (row.EmployeeId == null)
                {
                    continue;
                }
                if (!byEmployee.ContainsKey(row.EmployeeId.Value))
                {
                    byEmployee[row.EmployeeId.Value] = new List<AttendanceView>();
                }
                byEmployee[row.EmployeeId.Value].Add(row);
            }

            ReportData report = new ReportData();
            report.Title = "تقرير الحضور الشهري";
            report.PeriodText = "الشهر: " + year + "-" + month.ToString("00");
            report.AddColumn("EmployeeCode", "كود الموظف", 70);
            report.AddColumn("EmployeeName", "اسم الموظف", 150);
            report.AddColumn("DepartmentName", "القسم", 120);
            report.AddColumn("ScheduledDays", "أيام الجدول", 70);
            report.AddColumn("PresentDays", "أيام الحضور", 70);
            report.AddColumn("AbsentDays", "الغياب", 60);
            report.AddColumn("LateCount", "مرات التأخير", 70);
            report.AddColumn("LateMinutes", "دقائق التأخير", 75);
            report.AddColumn("EarlyCount", "مرات المبكر", 70);
            report.AddColumn("EarlyMinutes", "دقائق المبكر", 75);
            report.AddColumn("MissingPunch", "بصمات ناقصة", 70);
            report.AddColumn("LeaveDays", "أيام إجازة", 70);
            report.AddColumn("WorkedH", "ساعات العمل", 70);
            report.AddColumn("OvertimeH", "ساعات إضافية", 75);

            long totalWorked = 0;
            long totalOvertime = 0;
            List<int> employeeIds = new List<int>(byEmployee.Keys);
            employeeIds.Sort();
            foreach (int empId in employeeIds)
            {
                DailyTotals totals = Summarize(byEmployee[empId]);
                AttendanceView sample = byEmployee[empId][0];
                report.AddRow(sample.EmployeeCode, sample.EmployeeName, sample.DepartmentName,
                    totals.ScheduledDays.ToString(), totals.PresentDays.ToString(),
                    totals.AbsentDays.ToString(), totals.LateCount.ToString(),
                    totals.LateMinutes.ToString(), totals.EarlyCount.ToString(),
                    totals.EarlyMinutes.ToString(), totals.MissingPunch.ToString(),
                    totals.LeaveDays.ToString(), OvertimeBllFormat(totals.WorkedMinutes),
                    OvertimeBllFormat(totals.OvertimeMinutes));
                totalWorked += totals.WorkedMinutes;
                totalOvertime += totals.OvertimeMinutes;
            }
            report.TotalsRow = TotalRow(report, byEmployee.Count, totalWorked, totalOvertime,
                "مجموع ساعات العمل (الإضافي):",
                OvertimeBllFormat((int)totalWorked) + " (" + OvertimeBllFormat((int)totalOvertime) + ")");
            return report;
        }

        /// <summary>تحليلي: ملخص التأخير حسب القسم لشهر محدد (مرات، دقائق، متوسط، أكثر يوم تأخيرًا).</summary>
        public static ReportData LateByDepartment(int year, int month)
        {
            Guard("Reports.View");
            DateTime fromDate = new DateTime(year, month, 1);
            DateTime toDate = fromDate.AddMonths(1).AddDays(-1);
            List<AttendanceView> rows = AttendanceDAL.Browse(fromDate, toDate, null, null, MaxRows);

            List<string> deptOrder = new List<string>(); // insertion order keeps stable output
            Dictionary<string, System.Collections.Generic.HashSet<int>> deptEmployees =
                new Dictionary<string, System.Collections.Generic.HashSet<int>>(StringComparer.Ordinal);
            Dictionary<string, int> deptLateCount = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> deptLateMinutes = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, Dictionary<int, int>> deptWorstDay =
                new Dictionary<string, Dictionary<int, int>>(StringComparer.Ordinal); // dept -> (day -> late minutes)

            foreach (AttendanceView row in rows)
            {
                if (row.DepartmentId == null)
                {
                    continue;
                }
                string dept = string.IsNullOrEmpty(row.DepartmentName) ? "بدون قسم" : row.DepartmentName;
                if (!deptEmployees.ContainsKey(dept))
                {
                    deptOrder.Add(dept);
                    deptEmployees[dept] = new System.Collections.Generic.HashSet<int>();
                    deptLateCount[dept] = 0;
                    deptLateMinutes[dept] = 0;
                    deptWorstDay[dept] = new Dictionary<int, int>();
                }
                if (row.EmployeeId != null)
                {
                    deptEmployees[dept].Add(row.EmployeeId.Value);
                }
                int lateMinutes = row.LateMinutes ?? 0;
                if (lateMinutes > 0 && row.AttDate.HasValue)
                {
                    deptLateCount[dept] += 1;
                    deptLateMinutes[dept] += lateMinutes;
                    int day = row.AttDate.Value.Day;
                    Dictionary<int, int> byDay = deptWorstDay[dept];
                    if (!byDay.ContainsKey(day))
                    {
                        byDay[day] = 0;
                    }
                    byDay[day] += lateMinutes;
                }
            }

            ReportData report = new ReportData();
            report.Title = "ملخص التأخير حسب القسم";
            report.PeriodText = "الشهر: " + year + "-" + month.ToString("00");
            report.AddColumn("DepartmentName", "القسم", 140);
            report.AddColumn("Employees", "عدد الموظفين", 80);
            report.AddColumn("LateCount", "مرات التأخير", 80);
            report.AddColumn("LateMinutes", "دقائق التأخير", 80);
            report.AddColumn("AvgMinutes", "متوسط الدقائق/مرة", 90);
            report.AddColumn("WorstDay", "أكثر يوم تأخيرًا", 90);

            int totalLateCount = 0;
            int totalLateMinutes = 0;
            foreach (string dept in deptOrder)
            {
                int count = deptLateCount[dept];
                int minutes = deptLateMinutes[dept];
                int worstDay = 0;
                int worstMinutes = 0;
                foreach (System.Collections.Generic.KeyValuePair<int, int> pair in deptWorstDay[dept])
                {
                    if (pair.Value > worstMinutes)
                    {
                        worstMinutes = pair.Value;
                        worstDay = pair.Key;
                    }
                }
                string average = count > 0 ? Convert.ToInt32(Math.Round((double)minutes / count, MidpointRounding.AwayFromZero)).ToString() : "0";
                report.AddRow(dept, deptEmployees[dept].Count.ToString(), count.ToString(),
                    minutes.ToString(), average, worstDay > 0 ? worstDay.ToString() : "—");
                totalLateCount += count;
                totalLateMinutes += minutes;
            }

            List<string> totals = new List<string>();
            for (int i = 0; i < report.Columns.Count; i++)
            {
                totals.Add(string.Empty);
            }
            totals[0] = "الإجمالي — عدد الأقسام: " + deptOrder.Count;
            totals[2] = totalLateCount.ToString();
            totals[3] = totalLateMinutes.ToString();
            report.TotalsRow = totals;
            return report;
        }

        /// <summary>تحليلي: المصفوفة الشهرية للحضور — صف لكل موظف وعمود لكل يوم (رموز يومية).</summary>
        public static ReportData AttendanceMatrixReport(int year, int month, int? departmentId)
        {
            Guard("Reports.View");
            DateTime fromDate = new DateTime(year, month, 1);
            DateTime toDate = fromDate.AddMonths(1).AddDays(-1);
            int daysInMonth = DateTime.DaysInMonth(year, month);
            List<AttendanceView> rows = AttendanceDAL.Browse(fromDate, toDate, null,
                departmentId == 0 ? (int?)null : departmentId, MaxRows);

            List<int> employeeOrder = new List<int>(); // first-appearance order by code groups
            Dictionary<int, Dictionary<int, string>> cells = new Dictionary<int, Dictionary<int, string>>();
            Dictionary<int, string> names = new Dictionary<int, string>();
            Dictionary<int, string> codes = new Dictionary<int, string>();
            Dictionary<int, string> departments = new Dictionary<int, string>();
            foreach (AttendanceView row in rows)
            {
                if (row.EmployeeId == null || !row.AttDate.HasValue)
                {
                    continue;
                }
                int empId = row.EmployeeId.Value;
                if (!cells.ContainsKey(empId))
                {
                    employeeOrder.Add(empId);
                    cells[empId] = new Dictionary<int, string>();
                    names[empId] = row.EmployeeName ?? "";
                    codes[empId] = row.EmployeeCode ?? "";
                    departments[empId] = string.IsNullOrEmpty(row.DepartmentName) ? "بدون قسم" : row.DepartmentName;
                }
                cells[empId][row.AttDate.Value.Day] = StatusChar(row.Status);
            }

            ReportData report = new ReportData();
            report.Title = "المصفوفة الشهرية للحضور";
            report.PeriodText = "الشهر: " + year + "-" + month.ToString("00");
            report.AddColumn("EmployeeCode", "الكود", 70);
            report.AddColumn("EmployeeName", "الموظف", 150);
            report.AddColumn("DepartmentName", "القسم", 110);
            for (int day = 1; day <= daysInMonth; day++)
            {
                report.AddColumn("D" + day, day.ToString(), 22);
            }
            report.AddColumn("PresentDays", "حضور", 50);
            report.AddColumn("LateCount", "تأخير", 50);
            report.AddColumn("AbsentDays", "غياب", 50);

            employeeOrder.Sort(delegate(int a, int b)
            {
                return string.CompareOrdinal(codes[a], codes[b]);
            });
            foreach (int empId in employeeOrder)
            {
                List<string> line = new List<string>();
                line.Add(codes[empId]);
                line.Add(names[empId]);
                line.Add(departments[empId]);
                int present = 0;
                int late = 0;
                int absent = 0;
                for (int day = 1; day <= daysInMonth; day++)
                {
                    string symbol;
                    if (!cells[empId].TryGetValue(day, out symbol))
                    {
                        symbol = "";
                    }
                    if (symbol == "ح" || symbol == "ت" || symbol == "م" || symbol == "أم")
                    {
                        present++;
                    }
                    else if (symbol == "غ")
                    {
                        absent++;
                    }
                    if (symbol == "ت")
                    {
                        late++;
                    }
                    line.Add(symbol);
                }
                line.Add(present.ToString());
                line.Add(late.ToString());
                line.Add(absent.ToString());
                report.Rows.Add(line);
            }
            return report;
        }

        /// <summary>Single-character Arabic symbol of a daily attendance status (matrix cells).</summary>
        private static string StatusChar(string status)
        {
            if (status == "Present") { return "ح"; }
            if (status == "Late") { return "ت"; }
            if (status == "EarlyLeave") { return "م"; }
            if (status == "Mission") { return "أم"; }
            if (status == "Absent") { return "غ"; }
            if (status == "Leave") { return "إج"; }
            if (status == "MissingPunch") { return "ن"; }
            if (status == "WeeklyRest") { return "ر"; }
            if (status == "Holiday") { return "ع"; }
            return status ?? "";
        }

        /// <summary>تقرير ملخص القسم (rule 19) — monthly aggregates per department.</summary>
        public static ReportData DepartmentMonthlySummary(int year, int month)
        {
            Guard("Reports.View");
            ReportData perEmployee = MonthlyAttendanceSummary(year, month, null, null);
            Dictionary<string, DailyTotals> byDepartment = new Dictionary<string, DailyTotals>();
            Dictionary<string, string> departmentOf = new Dictionary<string, string>();
            int columnIndex = IndexOfColumn(perEmployee, "DepartmentName");
            for (int i = 0; i < perEmployee.Rows.Count; i++)
            {
                List<string> row = perEmployee.Rows[i];
                string department = row[columnIndex];
                if (string.IsNullOrEmpty(department))
                {
                    department = "غير محدد";
                }
                if (!byDepartment.ContainsKey(department))
                {
                    byDepartment[department] = new DailyTotals();
                    departmentOf[department] = row[0];
                }
                DailyTotals totals = byDepartment[department];
                totals.PresentDays += ParseInt(row[4]);
                totals.AbsentDays += ParseInt(row[5]);
                totals.LateCount += ParseInt(row[6]);
                totals.LateMinutes += ParseInt(row[7]);
                totals.EarlyCount += ParseInt(row[8]);
                totals.EarlyMinutes += ParseInt(row[9]);
                totals.MissingPunch += ParseInt(row[10]);
                totals.LeaveDays += ParseInt(row[11]);
                totals.WorkedMinutes += ParseHm(row[12]);
                totals.OvertimeMinutes += ParseHm(row[13]);
            }

            ReportData report = new ReportData();
            report.Title = "تقرير ملخص القسم الشهري";
            report.PeriodText = "الشهر: " + year + "-" + month.ToString("00");
            report.AddColumn("DepartmentName", "القسم", 150);
            report.AddColumn("PresentDays", "أيام الحضور", 75);
            report.AddColumn("AbsentDays", "الغياب", 60);
            report.AddColumn("LateCount", "مرات التأخير", 75);
            report.AddColumn("LateMinutes", "دقائق التأخير", 75);
            report.AddColumn("EarlyCount", "مرات المبكر", 75);
            report.AddColumn("EarlyMinutes", "دقائق المبكر", 75);
            report.AddColumn("MissingPunch", "بصمات ناقصة", 70);
            report.AddColumn("LeaveDays", "أيام إجازة", 70);
            report.AddColumn("WorkedH", "ساعات العمل", 75);
            report.AddColumn("OvertimeH", "ساعات إضافية", 75);

            long totalWorked = 0;
            long totalOvertime = 0;
            foreach (string department in byDepartment.Keys)
            {
                DailyTotals totals = byDepartment[department];
                report.AddRow(department, totals.PresentDays.ToString(), totals.AbsentDays.ToString(),
                    totals.LateCount.ToString(), totals.LateMinutes.ToString(),
                    totals.EarlyCount.ToString(), totals.EarlyMinutes.ToString(),
                    totals.MissingPunch.ToString(), totals.LeaveDays.ToString(),
                    OvertimeBllFormat(totals.WorkedMinutes), OvertimeBllFormat(totals.OvertimeMinutes));
                totalWorked += totals.WorkedMinutes;
                totalOvertime += totals.OvertimeMinutes;
            }
            report.TotalsRow = TotalRow(report, byDepartment.Count, totalWorked, totalOvertime,
                "مجموع ساعات العمل (الإضافي):",
                OvertimeBllFormat((int)totalWorked) + " (" + OvertimeBllFormat((int)totalOvertime) + ")");
            return report;
        }
    }
}
