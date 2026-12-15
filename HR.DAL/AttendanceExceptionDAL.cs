using System;
using System.Data.Common;
using System.Collections.Generic;
using HR.Entities;

namespace HR.DAL
{
    /// <summary>
    /// Read/delete access to the [AttendanceExceptions] registry. Engine rows
    /// (CreatedBy IS NULL) are regenerated on every recalculation; only manual
    /// rows (CreatedBy NOT NULL) are meant to be removed by the administrator.
    /// </summary>
    public static class AttendanceExceptionDAL
    {
        public static List<AttendanceExceptionView> Browse(int? employeeId, DateTime? fromDate,
            DateTime? toDate, string excType, int maxRows)
        {
            return Browse(employeeId, fromDate, toDate, excType, maxRows, null, null);
        }

        /// <summary>U2: optional Section/JobTitle scope on the Employees alias
        /// (additive read-only filter; the five-argument overload keeps every
        /// existing caller unchanged).</summary>
        public static List<AttendanceExceptionView> Browse(int? employeeId, DateTime? fromDate,
            DateTime? toDate, string excType, int maxRows, int? sectionId, int? jobTitleId)
        {
            string sql =
                "SELECT TOP " + maxRows + " x.ExceptionId, x.EmployeeId, e.EmployeeCode, e.FullNameAr, x.AttDate, " +
                "x.ExcType, x.ExcValue, x.CreatedBy, x.CreatedAt " +
                "FROM (AttendanceExceptions x INNER JOIN Employees e ON x.EmployeeId = e.EmployeeId) WHERE 1 = 1";
            List<DbParameter> parameters = new List<DbParameter>();
            if (employeeId != null)
            {
                sql += " AND x.EmployeeId = ?";
                parameters.Add(Db.P(employeeId.Value));
            }
            if (fromDate != null)
            {
                sql += " AND x.AttDate >= ?";
                parameters.Add(Db.PDate(fromDate.Value.Date));
            }
            if (toDate != null)
            {
                sql += " AND x.AttDate <= ?";
                parameters.Add(Db.PDate(toDate.Value.Date));
            }
            if (!string.IsNullOrEmpty(excType))
            {
                sql += " AND x.ExcType = ?";
                parameters.Add(Db.P(excType));
            }
            if (sectionId != null)
            {
                sql += " AND e.SectionId = ?";
                parameters.Add(Db.PNullableId(sectionId));
            }
            if (jobTitleId != null)
            {
                sql += " AND e.JobTitleId = ?";
                parameters.Add(Db.PNullableId(jobTitleId));
            }
            sql += " ORDER BY x.AttDate DESC, x.ExceptionId DESC";
            return Db.ReadList(sql, MapView, parameters.ToArray());
        }

        public static int? CreatedByOf(int exceptionId)
        {
            object value = Db.ExecuteScalar(
                "SELECT CreatedBy FROM AttendanceExceptions WHERE ExceptionId = ?", Db.P(exceptionId));
            if (value == null || value == DBNull.Value)
            {
                return (int?)null;
            }
            return Convert.ToInt32(value);
        }

        public static void Delete(int exceptionId)
        {
            Db.ExecuteNonQuery("DELETE FROM AttendanceExceptions WHERE ExceptionId = ?", Db.P(exceptionId));
        }

        /// <summary>Arabic display name of an engine exception type. Shared by
        /// the exceptions screen, the engine screen and the daily attendance
        /// report (the mapping lives here because HR.Services references the
        /// DAL but not the BLL).</summary>
        public static string TypeName(string excType)
        {
            if (excType == "BadShift") { return "وردية غير محددة"; }
            if (excType == "Absent") { return "غائب"; }
            if (excType == "MissingPunch") { return "بصمة ناقصة"; }
            if (excType == "ExtraPunch") { return "بصمة زائدة"; }
            if (excType == "Late") { return "تأخير (دقائق)"; }
            if (excType == "EarlyLeave") { return "انصراف مبكر (دقائق)"; }
            if (excType == "OverContinuous") { return "تجاوز ساعات متواصلة"; }
            if (excType == "LateSettlement") { return "تأخير يستوجب تسوية (إحالة للشئون القانونية)"; }
            if (excType == "LateAllowanceExceeded") { return "تجاوز سقف التأخير الشهري (مجازاة)"; }
            if (excType == "LeaveWithPunch") { return "حضور/بصمات في يوم إجازة معتمدة"; }
            return excType;
        }

        /// <summary>
        /// Multi-case summary for the daily attendance surfaces. Key
        /// "employeeId|date.Ticks" → Arabic type names (with values) joined
        /// by "+" so multi-case days (late + early leave, missing punch +
        /// late, punches on approved leave) are all shown.</summary>
        public static Dictionary<string, string> SummaryByDay(int? employeeId, DateTime fromDate,
            DateTime toDate, int maxRows)
        {
            List<AttendanceExceptionView> rows = Browse(employeeId, fromDate.Date,
                toDate.Date, null, maxRows);
            Dictionary<string, List<string>> grouped = new Dictionary<string, List<string>>();
            foreach (AttendanceExceptionView row in rows)
            {
                if (row.EmployeeId == null || row.AttDate == null || string.IsNullOrEmpty(row.ExcType))
                {
                    continue;
                }
                string key = row.EmployeeId.Value + "|" + row.AttDate.Value.Date.Ticks;
                List<string> names;
                if (!grouped.TryGetValue(key, out names))
                {
                    names = new List<string>();
                    grouped[key] = names;
                }
                names.Add(DisplayText(row));
            }
            Dictionary<string, string> summary = new Dictionary<string, string>();
            foreach (KeyValuePair<string, List<string>> pair in grouped)
            {
                pair.Value.Reverse();
                summary[pair.Key] = string.Join(" + ", pair.Value.ToArray());
            }
            return summary;
        }

        private static string DisplayText(AttendanceExceptionView row)
        {
            string name = TypeName(row.ExcType);
            if (row.ExcValue != null &&
                (row.ExcType == "Late" || row.ExcType == "EarlyLeave" ||
                 row.ExcType == "LateSettlement" || row.ExcType == "LateAllowanceExceeded"))
            {
                name += " " + row.ExcValue.Value;
            }
            return name;
        }

        private static AttendanceExceptionView MapView(DbDataReader r)
        {
            AttendanceExceptionView view = new AttendanceExceptionView();
            view.ExceptionId = r.GetInt32(0);
            view.EmployeeId = r.IsDBNull(1) ? (int?)null : r.GetInt32(1);
            view.EmployeeCode = r.IsDBNull(2) ? null : r.GetString(2);
            view.EmployeeName = r.IsDBNull(3) ? null : r.GetString(3);
            view.AttDate = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4);
            view.ExcType = r.IsDBNull(5) ? null : r.GetString(5);
            view.ExcValue = r.IsDBNull(6) ? (int?)null : Convert.ToInt32(r.GetValue(6));
            view.CreatedBy = r.IsDBNull(7) ? (int?)null : Convert.ToInt32(r.GetValue(7));
            view.CreatedAt = r.IsDBNull(8) ? (DateTime?)null : r.GetDateTime(8);
            return view;
        }
    }
}
