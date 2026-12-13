using System;
using System.Collections.Generic;
using HR.Entities;
using System.Data.Common;

namespace HR.DAL
{
    /// <summary>
    /// Append-only data access for the leave balance ledger (rule 5.4).
    /// Rows are never updated or deleted - corrections are reverse entries.
    /// The idempotency guard (LeaveId + EntryKind) lives inside the insert
    /// transaction so a double-post of the same request is impossible even
    /// under concurrent clicks (rule 23).
    /// </summary>
    public static class LeaveLedgerDAL
    {
        /// <summary>
        /// Inserts one ledger row and enforces the (LeaveId, EntryKind)
        /// idempotency rule inside the same transaction. Returns the new
        /// LedgerId; returns -1 when an identical movement already exists
        /// (the caller treats that as "already posted", not as an error).
        /// </summary>
        public static int InsertIdempotent(LeaveLedgerEntry entry)
        {
            return Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                if (entry.LeaveId != null)
                {
                    using (DbCommand exists = Db.CreateCommand(
                        "SELECT COUNT(*) FROM LeaveLedger WHERE LeaveId = ? AND EntryKind = ?",
                        connection, transaction))
                    {
                        Db.Add(exists, Db.PNullableId(entry.LeaveId));
                        Db.Add(exists, Db.P(entry.EntryKind ?? string.Empty));
                        if (Convert.ToInt32(exists.ExecuteScalar()) > 0)
                        {
                            return -1;
                        }
                    }
                }
                using (DbCommand command = Db.CreateCommand(
                    "INSERT INTO LeaveLedger (EmployeeId, LeaveTypeId, FiscalYear, EntryKind, Amount, " +
                    "BalanceBefore, BalanceAfter, LeaveId, PermissionId, UserName, Notes, CreatedAt) " +
                    "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, Now())",
                    connection, transaction))
                {
                    Db.Add(command, Db.PNullableId(entry.EmployeeId));
                    Db.Add(command, Db.PNullableId(entry.LeaveTypeId));
                    Db.Add(command, Db.PNullableId(entry.FiscalYear));
                    Db.Add(command, Db.P(entry.EntryKind ?? string.Empty));
                    Db.Add(command, Db.P(entry.Amount ?? 0m));
                    Db.Add(command, Db.P(entry.BalanceBefore));
                    Db.Add(command, Db.P(entry.BalanceAfter));
                    Db.Add(command, Db.PNullableId(entry.LeaveId));
                    Db.Add(command, Db.PNullableId(entry.PermissionId));
                    Db.Add(command, Db.P(entry.UserName ?? string.Empty));
                    Db.Add(command, Db.P(entry.Notes ?? string.Empty));
                    command.ExecuteNonQuery();
                }
                using (DbCommand identity = Db.CreateCommand("SELECT @@IDENTITY", connection, transaction))
                {
                    return Convert.ToInt32(identity.ExecuteScalar());
                }
            });
        }

        /// <summary>True when a movement of the given kind already exists for the request.</summary>
        public static bool ExistsForLeave(int leaveId, string entryKind)
        {
            return Db.Count(
                "SELECT COUNT(*) FROM LeaveLedger WHERE LeaveId = ? AND EntryKind = ?",
                Db.P(leaveId), Db.P(entryKind ?? string.Empty)) > 0;
        }

        /// <summary>Movements of one employee (optionally filtered by type and
        /// fiscal year). entryKind narrows to ONE movement kind - the
        /// idempotency probes MUST use it, because a bare row cap could hide
        /// the probed row behind other kinds and break the no-double-movement
        /// guarantees (rules 10/23).</summary>
        public static List<LeaveLedgerEntry> List(int? employeeId, int? leaveTypeId,
            int? fiscalYear, int maxRows, string entryKind = null)
        {
            string sql =
                "SELECT TOP " + maxRows + " LedgerId, EmployeeId, LeaveTypeId, FiscalYear, EntryKind, " +
                "Amount, BalanceBefore, BalanceAfter, LeaveId, PermissionId, UserName, Notes, CreatedAt " +
                "FROM LeaveLedger WHERE 1 = 1";
            List<DbParameter> parameters = new List<DbParameter>();
            if (employeeId != null)
            {
                sql += " AND EmployeeId = ?";
                parameters.Add(Db.PNullableId(employeeId));
            }
            if (leaveTypeId != null)
            {
                sql += " AND LeaveTypeId = ?";
                parameters.Add(Db.PNullableId(leaveTypeId));
            }
            if (fiscalYear != null)
            {
                sql += " AND FiscalYear = ?";
                parameters.Add(Db.PNullableId(fiscalYear));
            }
            if (entryKind != null)
            {
                sql += " AND EntryKind = ?";
                parameters.Add(Db.P(entryKind));
            }
            sql += " ORDER BY LedgerId DESC";
            return Db.ReadList(sql, delegate(DbDataReader r) { return Map(r); },
                parameters.ToArray());
        }

        private static LeaveLedgerEntry Map(DbDataReader r)
        {
            LeaveLedgerEntry row = new LeaveLedgerEntry();
            row.LedgerId = Convert.ToInt32(r.GetValue(0));
            row.EmployeeId = r.IsDBNull(1) ? (int?)null : Convert.ToInt32(r.GetValue(1));
            row.LeaveTypeId = r.IsDBNull(2) ? (int?)null : Convert.ToInt32(r.GetValue(2));
            row.FiscalYear = r.IsDBNull(3) ? (int?)null : Convert.ToInt32(r.GetValue(3));
            row.EntryKind = r.IsDBNull(4) ? null : r.GetString(4);
            row.Amount = r.IsDBNull(5) ? (decimal?)null : Convert.ToDecimal(r.GetValue(5));
            row.BalanceBefore = r.IsDBNull(6) ? (decimal?)null : Convert.ToDecimal(r.GetValue(6));
            row.BalanceAfter = r.IsDBNull(7) ? (decimal?)null : Convert.ToDecimal(r.GetValue(7));
            row.LeaveId = r.IsDBNull(8) ? (int?)null : Convert.ToInt32(r.GetValue(8));
            row.PermissionId = r.IsDBNull(9) ? (int?)null : Convert.ToInt32(r.GetValue(9));
            row.UserName = r.IsDBNull(10) ? null : r.GetString(10);
            row.Notes = r.IsDBNull(11) ? null : r.GetString(11);
            row.CreatedAt = r.IsDBNull(12) ? (DateTime?)null : r.GetDateTime(12);
            return row;
        }
    }
}
