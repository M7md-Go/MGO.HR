using System;
using System.Collections.Generic;
using HR.Entities;

using System.Data.Common;
namespace HR.DAL
{
    /// <summary>
    /// Leave persistence (rule 15): types with editable annual quotas, requests
    /// and per-employee/year/type balances. Balance usage is always recomputed
    /// from the SUM of approved requests, never incremented in place, so the
    /// quota never drifts after edits, rejections or multi-station changes.
    /// All statements parameterized.
    /// </summary>
    public static class LeaveDAL
    {
        public static List<LeaveType> GetTypes()
        {
            return Db.ReadList(
                "SELECT LeaveTypeId, LeaveTypeCode, TypeName, AnnualDays, IsPaid, RequiresDoc FROM LeaveTypes ORDER BY LeaveTypeId",
                MapType);
        }

        public static LeaveType GetTypeById(int leaveTypeId)
        {
            List<LeaveType> rows = Db.ReadList(
                "SELECT LeaveTypeId, LeaveTypeCode, TypeName, AnnualDays, IsPaid, RequiresDoc FROM LeaveTypes WHERE LeaveTypeId = ?",
                MapType, Db.P(leaveTypeId));
            return rows.Count > 0 ? rows[0] : null;
        }

        private static LeaveType MapType(DbDataReader r)
        {
            LeaveType row = new LeaveType();
            row.LeaveTypeId = r.GetInt32(0);
            row.LeaveTypeCode = r.GetString(1);
            row.TypeName = r.GetString(2);
            row.AnnualDays = r.IsDBNull(3) ? (int?)null : Convert.ToInt32(r.GetValue(3));
            row.IsPaid = r.IsDBNull(4) ? (bool?)null : r.GetBoolean(4);
            row.RequiresDoc = r.IsDBNull(5) ? (bool?)null : r.GetBoolean(5);
            return row;
        }

        public static void UpdateTypeQuota(int leaveTypeId, int? annualDays, bool? isPaid, bool? requiresDoc)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeaveTypes SET AnnualDays = ?, IsPaid = ?, RequiresDoc = ? WHERE LeaveTypeId = ?",
                Db.P(annualDays ?? 0), Db.PBool(isPaid), Db.PBool(requiresDoc), Db.P(leaveTypeId));
        }

        public static LeaveRequestView GetRequestView(int leaveId)
        {
            List<LeaveRequestView> rows = Db.ReadList(
                "SELECT v.LeaveId, v.EmployeeId, e.EmployeeCode, e.FullNameAr, v.LeaveTypeId, t.TypeName, " +
                "v.StartDate, v.EndDate, v.DaysCount, v.Reason, v.RejectReason, v.Status, v.ApprovedBy, v.CreatedAt " +
                "FROM (LeaveRequests v INNER JOIN Employees e ON v.EmployeeId = e.EmployeeId) " +
                "LEFT JOIN LeaveTypes t ON v.LeaveTypeId = t.LeaveTypeId WHERE v.LeaveId = ?",
                MapRequestView, Db.P(leaveId));
            return rows.Count > 0 ? rows[0] : null;
        }

        public static List<LeaveRequestView> SearchRequests(string status, int? employeeId,
            DateTime? fromDate, DateTime? toDate, int maxRows)
        {
            return SearchRequests(status, employeeId, fromDate, toDate, maxRows, null, null);
        }

        /// <summary>U2: optional Section/JobTitle scope on the Employees alias
        /// (additive read-only filter; the five-argument overload keeps every
        /// existing caller unchanged).</summary>
        public static List<LeaveRequestView> SearchRequests(string status, int? employeeId,
            DateTime? fromDate, DateTime? toDate, int maxRows, int? sectionId, int? jobTitleId)
        {
            string sql =
                "SELECT TOP " + maxRows + " v.LeaveId, v.EmployeeId, e.EmployeeCode, e.FullNameAr, v.LeaveTypeId, t.TypeName, " +
                "v.StartDate, v.EndDate, v.DaysCount, v.Reason, v.RejectReason, v.Status, v.ApprovedBy, v.CreatedAt " +
                "FROM (LeaveRequests v INNER JOIN Employees e ON v.EmployeeId = e.EmployeeId) " +
                "LEFT JOIN LeaveTypes t ON v.LeaveTypeId = t.LeaveTypeId WHERE 1 = 1";
            List<DbParameter> parameters = new List<DbParameter>();
            if (!string.IsNullOrEmpty(status))
            {
                sql += " AND v.Status = ?";
                parameters.Add(Db.P(status));
            }
            if (employeeId != null)
            {
                sql += " AND v.EmployeeId = ?";
                parameters.Add(Db.P(employeeId.Value));
            }
            if (fromDate != null)
            {
                sql += " AND v.EndDate >= ?";
                parameters.Add(Db.PDate(fromDate.Value));
            }
            if (toDate != null)
            {
                sql += " AND v.StartDate <= ?";
                parameters.Add(Db.PDate(toDate.Value));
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
            sql += " ORDER BY v.StartDate DESC, v.LeaveId DESC";
            return Db.ReadList(sql, MapRequestView, parameters.ToArray());
        }

        private static LeaveRequestView MapRequestView(DbDataReader r)
        {
            LeaveRequestView row = new LeaveRequestView();
            row.LeaveId = r.GetInt32(0);
            row.EmployeeId = r.IsDBNull(1) ? (int?)null : r.GetInt32(1);
            row.EmployeeCode = r.IsDBNull(2) ? null : r.GetString(2);
            row.EmployeeName = r.IsDBNull(3) ? null : r.GetString(3);
            row.LeaveTypeId = r.IsDBNull(4) ? (int?)null : Convert.ToInt32(r.GetValue(4));
            row.TypeName = r.IsDBNull(5) ? null : r.GetString(5);
            row.StartDate = r.IsDBNull(6) ? (DateTime?)null : r.GetDateTime(6);
            row.EndDate = r.IsDBNull(7) ? (DateTime?)null : r.GetDateTime(7);
            row.DaysCount = r.IsDBNull(8) ? (decimal?)null : Convert.ToDecimal(r.GetValue(8));
            row.Reason = r.IsDBNull(9) ? null : r.GetString(9);
            row.RejectReason = r.IsDBNull(10) ? null : r.GetString(10);
            row.Status = r.IsDBNull(11) ? null : r.GetString(11);
            row.ApprovedBy = r.IsDBNull(12) ? (int?)null : Convert.ToInt32(r.GetValue(12));
            row.CreatedAt = r.IsDBNull(13) ? (DateTime?)null : r.GetDateTime(13);
            return row;
        }

        public static int InsertRequest(LeaveRequest request)
        {
            return Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                using (DbCommand command = Db.CreateCommand(
                    "INSERT INTO LeaveRequests (EmployeeId, LeaveTypeId, StartDate, EndDate, DaysCount, Reason, Status, CreatedAt, CreatedBy) " +
                    "VALUES (?, ?, ?, ?, ?, ?, 'Pending', Now(), ?)",
                    connection, transaction))
                {
                    Db.Add(command, Db.P(request.EmployeeId ?? 0));
                    Db.Add(command, Db.P(request.LeaveTypeId ?? 0));
                    Db.Add(command, Db.PDateRequired(request.StartDate));
                    Db.Add(command, Db.PDateRequired(request.EndDate));
                    Db.Add(command, Db.P(request.DaysCount ?? 0));
                    Db.Add(command, Db.P(request.Reason ?? string.Empty));
                    Db.Add(command, Db.PNullableId(request.CreatedBy));
                    command.ExecuteNonQuery();
                }
                using (DbCommand identity = Db.CreateCommand("SELECT @@IDENTITY", connection, transaction))
                {
                    return Convert.ToInt32(identity.ExecuteScalar());
                }
            });
        }

        public static void UpdateRequest(int leaveId, int leaveTypeId, DateTime startDate, DateTime endDate,
            decimal daysCount, string reason)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeaveRequests SET LeaveTypeId = ?, StartDate = ?, EndDate = ?, DaysCount = ?, Reason = ? WHERE LeaveId = ?",
                Db.P(leaveTypeId), Db.PDate(leavingDate(startDate)), Db.PDate(leavingDate(endDate)),
                Db.P(daysCount), Db.P(reason ?? string.Empty), Db.P(leaveId));
        }

        private static DateTime? leavingDate(DateTime value)
        {
            return value.Date;
        }

        public static void SetRequestStatus(int leaveId, string status, int? approvedBy)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeaveRequests SET Status = ?, ApprovedBy = ? WHERE LeaveId = ?",
                Db.P(status), Db.PNullableId(approvedBy), Db.P(leaveId));
        }

        public static void SetRequestStatus(int leaveId, string status, int? approvedBy, string rejectReason)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeaveRequests SET Status = ?, ApprovedBy = ?, RejectReason = ? WHERE LeaveId = ?",
                Db.P(status), Db.PNullableId(approvedBy), Db.P(rejectReason), Db.P(leaveId));
        }

        public static void SetRejectReason(int leaveId, string rejectReason)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeaveRequests SET RejectReason = ? WHERE LeaveId = ?",
                Db.P(rejectReason), Db.P(leaveId));
        }

        public static bool HasOverlappingRequests(int employeeId, DateTime startDate, DateTime endDate, int? excludeLeaveId)
        {
            // Posted requests still occupy their period (deduction already
            // registered in the ledger), so the overlap guard includes them.
            return Db.Count(
                "SELECT COUNT(*) FROM LeaveRequests WHERE EmployeeId = ? AND Status IN ('Pending', 'Approved', 'Posted') " +
                "AND StartDate <= ? AND EndDate >= ? AND LeaveId <> ?",
                Db.P(employeeId), Db.PDate(endDate), Db.PDate(startDate), Db.P(excludeLeaveId ?? 0)) > 0;
        }

        /// <summary>
        /// SUM of DaysCount over deducted requests inside an explicit date
        /// window (balance source of truth). The window is the FISCAL YEAR
        /// (default 1/7 → 30/6) resolved by LeaveBLL — the DAL stays
        /// year-label agnostic. Deducted statuses are 'Approved' (legacy rows
        /// predating the ledger) and 'Posted' (deduction registered in the
        /// ledger) — the amount is deducted exactly once either way.
        /// </summary>
        public static decimal UsedDaysInWindow(int employeeId, int leaveTypeId,
            DateTime fromDate, DateTime toExclusive)
        {
            object value = Db.ExecuteScalar(
                "SELECT SUM(DaysCount) FROM LeaveRequests WHERE EmployeeId = ? AND Status IN ('Approved', 'Posted') " +
                "AND LeaveTypeId = ? AND StartDate >= ? AND StartDate < ?",
                Db.P(employeeId), Db.P(leaveTypeId), Db.PDate(fromDate), Db.PDate(toExclusive));
            return value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value);
        }

        /// <summary>SUM over every year (Hajj-once-a-lifetime check).</summary>
        public static decimal UsedDaysAllYears(int employeeId, int leaveTypeId)
        {
            object value = Db.ExecuteScalar(
                "SELECT SUM(DaysCount) FROM LeaveRequests WHERE EmployeeId = ? AND Status IN ('Approved', 'Posted') AND LeaveTypeId = ?",
                Db.P(employeeId), Db.P(leaveTypeId));
            return value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value);
        }

        public static LeaveBalance GetBalance(int employeeId, int year, int leaveTypeId)
        {
            List<LeaveBalance> rows = Db.ReadList(
                "SELECT BalanceId, EmployeeId, YearVal, LeaveTypeId, QuotaDays, UsedDays, Remaining " +
                "FROM LeaveBalances WHERE EmployeeId = ? AND YearVal = ? AND LeaveTypeId = ?",
                MapBalance, Db.P(employeeId), Db.P(year), Db.P(leaveTypeId));
            return rows.Count > 0 ? rows[0] : null;
        }

        private static LeaveBalance MapBalance(DbDataReader r)
        {
            LeaveBalance row = new LeaveBalance();
            row.BalanceId = r.GetInt32(0);
            row.EmployeeId = r.IsDBNull(1) ? (int?)null : r.GetInt32(1);
            row.YearVal = r.IsDBNull(2) ? (int?)null : Convert.ToInt32(r.GetValue(2));
            row.LeaveTypeId = r.IsDBNull(3) ? (int?)null : Convert.ToInt32(r.GetValue(3));
            row.QuotaDays = r.IsDBNull(4) ? (decimal?)null : Convert.ToDecimal(r.GetValue(4));
            row.UsedDays = r.IsDBNull(5) ? (decimal?)null : Convert.ToDecimal(r.GetValue(5));
            row.Remaining = r.IsDBNull(6) ? (decimal?)null : Convert.ToDecimal(r.GetValue(6));
            return row;
        }

        public static List<LeaveBalance> LoadBalances(int employeeId, int year)
        {
            return Db.ReadList(
                "SELECT BalanceId, EmployeeId, YearVal, LeaveTypeId, QuotaDays, UsedDays, Remaining " +
                "FROM LeaveBalances WHERE EmployeeId = ? AND YearVal = ? ORDER BY LeaveTypeId",
                MapBalance, Db.P(employeeId), Db.P(year));
        }

        /// <summary>All balance rows of one leave type in one balance year
        /// (the carry-forward run walks these per employee — rule 5.5).</summary>
        public static List<LeaveBalance> ListBalancesForYear(int year, int leaveTypeId)
        {
            return Db.ReadList(
                "SELECT BalanceId, EmployeeId, YearVal, LeaveTypeId, QuotaDays, UsedDays, Remaining " +
                "FROM LeaveBalances WHERE YearVal = ? AND LeaveTypeId = ? ORDER BY EmployeeId",
                MapBalance, Db.P(year), Db.P(leaveTypeId));
        }

        /// <summary>Number of balance rows stored for one balance year
        /// (fiscal-years screen shows how much of the year is initialized).</summary>
        public static int CountBalances(int year)
        {
            object value = Db.ExecuteScalar(
                "SELECT COUNT(*) FROM LeaveBalances WHERE YearVal = ?", Db.P(year));
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        /// <summary>
        /// ONE atomic carry-forward movement (rule 5.5): inside a single
        /// transaction it consumes the carried days from the old-year balance
        /// (documented by a CarryForwardOut ledger row), adds them to the
        /// new-year balance (CarryForwardIn row) and keeps both ledger rows
        /// idempotent - when a CarryForwardOut row already exists for the
        /// (employee, type, old year) the call returns -1 and changes NOTHING
        /// (no double carry on a repeated run, rules 10/23).
        /// </summary>
        public static int ApplyCarryForward(LeaveBalance oldRow, LeaveBalance newRow,
            decimal carriedDays, string userName, string notes)
        {
            return Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                using (DbCommand exists = Db.CreateCommand(
                    "SELECT COUNT(*) FROM LeaveLedger WHERE EmployeeId = ? AND LeaveTypeId = ? " +
                    "AND FiscalYear = ? AND EntryKind = 'CarryForwardOut'",
                    connection, transaction))
                {
                    Db.Add(exists, Db.PNullableId(oldRow.EmployeeId));
                    Db.Add(exists, Db.PNullableId(oldRow.LeaveTypeId));
                    Db.Add(exists, Db.PNullableId(oldRow.YearVal));
                    if (Convert.ToInt32(exists.ExecuteScalar()) > 0)
                    {
                        return -1;
                    }
                }
                decimal oldBefore = oldRow.Remaining ?? 0m;
                Db.ExecuteNonQueryOn(connection, transaction,
                    "UPDATE LeaveBalances SET QuotaDays = ?, UsedDays = ?, Remaining = ? WHERE BalanceId = ?",
                    Db.P(oldRow.QuotaDays ?? 0), Db.P(oldRow.UsedDays ?? 0), Db.P(oldRow.Remaining ?? 0),
                    Db.P(oldRow.BalanceId));
                using (DbCommand outEntry = Db.CreateCommand(
                    "INSERT INTO LeaveLedger (EmployeeId, LeaveTypeId, FiscalYear, EntryKind, Amount, " +
                    "BalanceBefore, BalanceAfter, LeaveId, PermissionId, UserName, Notes, CreatedAt) " +
                    "VALUES (?, ?, ?, 'CarryForwardOut', ?, ?, ?, NULL, NULL, ?, ?, Now())",
                    connection, transaction))
                {
                    Db.Add(outEntry, Db.PNullableId(oldRow.EmployeeId));
                    Db.Add(outEntry, Db.PNullableId(oldRow.LeaveTypeId));
                    Db.Add(outEntry, Db.PNullableId(oldRow.YearVal));
                    Db.Add(outEntry, Db.P(-carriedDays));
                    Db.Add(outEntry, Db.P(oldBefore));
                    Db.Add(outEntry, Db.P(oldBefore - carriedDays));
                    Db.Add(outEntry, Db.P(userName ?? string.Empty));
                    Db.Add(outEntry, Db.P(notes ?? string.Empty));
                    outEntry.ExecuteNonQuery();
                }
                using (DbCommand inEntry = Db.CreateCommand(
                    "INSERT INTO LeaveLedger (EmployeeId, LeaveTypeId, FiscalYear, EntryKind, Amount, " +
                    "BalanceBefore, BalanceAfter, LeaveId, PermissionId, UserName, Notes, CreatedAt) " +
                    "VALUES (?, ?, ?, 'CarryForwardIn', ?, ?, ?, NULL, NULL, ?, ?, Now())",
                    connection, transaction))
                {
                    decimal newBefore = newRow.Remaining ?? 0m;
                    Db.Add(inEntry, Db.PNullableId(newRow.EmployeeId));
                    Db.Add(inEntry, Db.PNullableId(newRow.LeaveTypeId));
                    Db.Add(inEntry, Db.PNullableId(newRow.YearVal));
                    Db.Add(inEntry, Db.P(carriedDays));
                    Db.Add(inEntry, Db.P(newBefore));
                    Db.Add(inEntry, Db.P(newBefore + carriedDays));
                    Db.Add(inEntry, Db.P(userName ?? string.Empty));
                    Db.Add(inEntry, Db.P(notes ?? string.Empty));
                    inEntry.ExecuteNonQuery();
                }
                using (DbCommand identity = Db.CreateCommand("SELECT @@IDENTITY", connection, transaction))
                {
                    return Convert.ToInt32(identity.ExecuteScalar());
                }
            });
        }

        /// <summary>Insert-or-update keyed by (EmployeeId, YearVal, LeaveTypeId) — UQ_LevBal.</summary>
        public static void UpsertBalance(LeaveBalance balance)
        {
            LeaveBalance existing = GetBalance(balance.EmployeeId ?? 0, balance.YearVal ?? 0, balance.LeaveTypeId ?? 0);
            if (existing == null)
            {
                Db.ExecuteNonQuery(
                    "INSERT INTO LeaveBalances (EmployeeId, YearVal, LeaveTypeId, QuotaDays, UsedDays, Remaining) " +
                    "VALUES (?, ?, ?, ?, ?, ?)",
                    Db.P(balance.EmployeeId ?? 0), Db.P(balance.YearVal ?? 0), Db.P(balance.LeaveTypeId ?? 0),
                    Db.P(balance.QuotaDays ?? 0), Db.P(balance.UsedDays ?? 0), Db.P(balance.Remaining ?? 0));
            }
            else
            {
                Db.ExecuteNonQuery(
                    "UPDATE LeaveBalances SET QuotaDays = ?, UsedDays = ?, Remaining = ? WHERE BalanceId = ?",
                    Db.P(balance.QuotaDays ?? 0), Db.P(balance.UsedDays ?? 0), Db.P(balance.Remaining ?? 0),
                    Db.P(existing.BalanceId));
            }
        }

        /// <summary>
        /// Sum of positive remainders of PREVIOUS years for one
        /// employee/type — the carry-over pool shown and usable in the
        /// annual balances grid.
        /// </summary>
        public static decimal CarryOver(int employeeId, int year, int leaveTypeId)
        {
            object value = Db.ExecuteScalar(
                "SELECT SUM(Remaining) FROM LeaveBalances WHERE EmployeeId = ? AND LeaveTypeId = ? " +
                "AND YearVal < ? AND Remaining > 0",
                Db.P(employeeId), Db.P(leaveTypeId), Db.P(year));
            return value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value);
        }

        /// <summary>Approved request count and day total inside a fiscal-year window (special usage grid).</summary>
        public static decimal[] ApprovedRequestStatsInWindow(int employeeId, int leaveTypeId,
            DateTime fromDate, DateTime toExclusive)
        {
            object value = Db.ExecuteScalar(
                "SELECT COUNT(*) FROM LeaveRequests WHERE EmployeeId = ? AND LeaveTypeId = ? " +
                "AND Status = 'Approved' AND StartDate >= ? AND StartDate < ?",
                Db.P(employeeId), Db.P(leaveTypeId), Db.PDate(fromDate), Db.PDate(toExclusive));
            int count = value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
            value = Db.ExecuteScalar(
                "SELECT SUM(DaysCount) FROM LeaveRequests WHERE EmployeeId = ? AND LeaveTypeId = ? " +
                "AND Status = 'Approved' AND StartDate >= ? AND StartDate < ?",
                Db.P(employeeId), Db.P(leaveTypeId), Db.PDate(fromDate), Db.PDate(toExclusive));
            decimal days = value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value);
            return new decimal[] { count, days };
        }

        /// <summary>
        /// Balance ledger across ALL employees for the organization-wide
        /// balances report: optional balance year, optional leave type.
        /// </summary>
        public static List<LeaveBalanceLedgerView> BrowseBalances(int? year, int? leaveTypeId)
        {
            string sql =
                "SELECT b.BalanceId, b.EmployeeId, e.EmployeeCode, e.FullNameAr, b.YearVal, " +
                "b.LeaveTypeId, t.LeaveTypeCode, t.TypeName, b.QuotaDays, b.UsedDays, b.Remaining " +
                "FROM ((LeaveBalances b INNER JOIN Employees e ON b.EmployeeId = e.EmployeeId) " +
                "LEFT JOIN LeaveTypes t ON b.LeaveTypeId = t.LeaveTypeId) WHERE 1 = 1";
            List<DbParameter> parameters = new List<DbParameter>();
            if (year != null)
            {
                sql += " AND b.YearVal = ?";
                parameters.Add(Db.P(year.Value));
            }
            if (leaveTypeId != null)
            {
                sql += " AND b.LeaveTypeId = ?";
                parameters.Add(Db.P(leaveTypeId.Value));
            }
            sql += " ORDER BY b.YearVal DESC, e.EmployeeCode, b.LeaveTypeId";
            return Db.ReadList(sql, MapBalanceLedger, parameters.ToArray());
        }

        private static LeaveBalanceLedgerView MapBalanceLedger(DbDataReader r)
        {
            LeaveBalanceLedgerView row = new LeaveBalanceLedgerView();
            row.BalanceId = Convert.ToInt32(r.GetValue(0));
            row.EmployeeId = r.IsDBNull(1) ? (int?)null : Convert.ToInt32(r.GetValue(1));
            row.EmployeeCode = r.IsDBNull(2) ? null : Convert.ToString(r.GetValue(2));
            row.EmployeeName = r.IsDBNull(3) ? null : Convert.ToString(r.GetValue(3));
            row.YearVal = r.IsDBNull(4) ? (int?)null : Convert.ToInt32(r.GetValue(4));
            row.LeaveTypeId = r.IsDBNull(5) ? (int?)null : Convert.ToInt32(r.GetValue(5));
            row.TypeCode = r.IsDBNull(6) ? null : Convert.ToString(r.GetValue(6));
            row.TypeName = r.IsDBNull(7) ? null : Convert.ToString(r.GetValue(7));
            row.QuotaDays = r.IsDBNull(8) ? (decimal?)null : Convert.ToDecimal(r.GetValue(8));
            row.UsedDays = r.IsDBNull(9) ? (decimal?)null : Convert.ToDecimal(r.GetValue(9));
            row.Remaining = r.IsDBNull(10) ? (decimal?)null : Convert.ToDecimal(r.GetValue(10));
            return row;
        }

        // ---- Posted workflow (LV phase 2) ----------------------------------

        /// <summary>Registers the posting: status → 'Posted' with the posting
        /// user/time and the policy snapshot used at calculation time (rule
        /// 22.1 - every request keeps the policy it was decided under).</summary>
        public static void SetRequestPosted(int leaveId, int? postedBy, string policySnapshot)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeaveRequests SET Status = 'Posted', ApprovedBy = ?, PostedAt = Now(), PostedBy = ?, PolicySnapshot = ? WHERE LeaveId = ?",
                Db.PNullableId(postedBy), Db.PNullableId(postedBy),
                Db.P(policySnapshot ?? string.Empty), Db.P(leaveId));
        }

        /// <summary>Cancellation of a posted request (rule 13.3): status →
        /// 'Cancelled'. The original ledger row stays; the refund is a NEW
        /// reverse entry, never an edit or deletion.</summary>
        public static void SetRequestCancelled(int leaveId, int? cancelledBy)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeaveRequests SET Status = 'Cancelled', PostedAt = NULL, PostedBy = ? WHERE LeaveId = ?",
                Db.PNullableId(cancelledBy), Db.P(leaveId));
        }

        /// <summary>Posting state of one request: PostedAt (null = not posted).</summary>
        public static DateTime? GetPostedAt(int leaveId)
        {
            object value = Db.ExecuteScalar(
                "SELECT PostedAt FROM LeaveRequests WHERE LeaveId = ?", Db.P(leaveId));
            return value == null || value == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(value);
        }

        /// <summary>Stores the policy snapshot used when the request was computed.</summary>
        public static void SetPolicySnapshot(int leaveId, string policySnapshot)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeaveRequests SET PolicySnapshot = ? WHERE LeaveId = ?",
                Db.P(policySnapshot ?? string.Empty), Db.P(leaveId));
        }
    }
}
