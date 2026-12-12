using System;
using System.Collections.Generic;
using HR.Entities;
using System.Data.Common;

namespace HR.DAL
{
    /// <summary>Persistence for early returns / cut-short approvals (rule 15).</summary>
    public static class LeaveEarlyReturnDAL
    {
        public static List<LeaveEarlyReturn> ListByLeave(int leaveId)
        {
            return Db.ReadList(
                "SELECT ReturnId, LeaveId, ActualReturnDate, ExpectedEndDate, Reason, RequestedBy, " +
                "ApprovedBy, RefundedDays, Notes, CreatedAt " +
                "FROM LeaveEarlyReturns WHERE LeaveId = ? ORDER BY ReturnId",
                Map, Db.P(leaveId));
        }

        public static List<LeaveEarlyReturn> List(DateTime? from, DateTime? to, int maxRows)
        {
            string sql =
                "SELECT TOP " + maxRows + " ReturnId, LeaveId, ActualReturnDate, ExpectedEndDate, Reason, RequestedBy, " +
                "ApprovedBy, RefundedDays, Notes, CreatedAt FROM LeaveEarlyReturns WHERE 1 = 1";
            List<DbParameter> parameters = new List<DbParameter>();
            if (from != null)
            {
                sql += " AND ActualReturnDate >= ?";
                parameters.Add(Db.PDate(from));
            }
            if (to != null)
            {
                sql += " AND ActualReturnDate <= ?";
                parameters.Add(Db.PDate(to));
            }
            sql += " ORDER BY ReturnId DESC";
            return Db.ReadList(sql, Map, parameters.ToArray());
        }

        /// <summary>Inserts the return record; the (LeaveId, ActualReturnDate) pair is guarded in-transaction.</summary>
        public static int Insert(LeaveEarlyReturn record)
        {
            return Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                using (DbCommand exists = Db.CreateCommand(
                    "SELECT COUNT(*) FROM LeaveEarlyReturns WHERE LeaveId = ? AND ActualReturnDate = ?",
                    connection, transaction))
                {
                    Db.Add(exists, Db.P(record.LeaveId ?? 0));
                    Db.Add(exists, Db.PDateRequired(record.ActualReturnDate));
                    if (Convert.ToInt32(exists.ExecuteScalar()) > 0)
                    {
                        return -1;
                    }
                }
                using (DbCommand command = Db.CreateCommand(
                    "INSERT INTO LeaveEarlyReturns (LeaveId, ActualReturnDate, ExpectedEndDate, Reason, " +
                    "RequestedBy, ApprovedBy, RefundedDays, Notes, CreatedAt) " +
                    "VALUES (?, ?, ?, ?, ?, ?, ?, ?, Now())",
                    connection, transaction))
                {
                    Db.Add(command, Db.P(record.LeaveId ?? 0));
                    Db.Add(command, Db.PDateRequired(record.ActualReturnDate));
                    Db.Add(command, Db.PDate(record.ExpectedEndDate));
                    Db.Add(command, Db.P(record.Reason ?? string.Empty));
                    Db.Add(command, Db.PNullableId(record.RequestedBy));
                    Db.Add(command, Db.PNullableId(record.ApprovedBy));
                    Db.Add(command, Db.P(record.RefundedDays ?? 0m));
                    Db.Add(command, Db.P(record.Notes ?? string.Empty));
                    command.ExecuteNonQuery();
                }
                using (DbCommand identity = Db.CreateCommand("SELECT @@IDENTITY", connection, transaction))
                {
                    return Convert.ToInt32(identity.ExecuteScalar());
                }
            });
        }

        public static void MarkApproved(int returnId, int? approvedBy, decimal refundedDays)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeaveEarlyReturns SET ApprovedBy = ?, RefundedDays = ? WHERE ReturnId = ?",
                Db.PNullableId(approvedBy), Db.P(refundedDays), Db.P(returnId));
        }

        private static LeaveEarlyReturn Map(DbDataReader r)
        {
            LeaveEarlyReturn row = new LeaveEarlyReturn();
            row.ReturnId = Convert.ToInt32(r.GetValue(0));
            row.LeaveId = Convert.ToInt32(r.GetValue(1));
            row.ActualReturnDate = r.IsDBNull(2) ? (DateTime?)null : r.GetDateTime(2);
            row.ExpectedEndDate = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3);
            row.Reason = r.IsDBNull(4) ? null : r.GetString(4);
            row.RequestedBy = r.IsDBNull(5) ? (int?)null : Convert.ToInt32(r.GetValue(5));
            row.ApprovedBy = r.IsDBNull(6) ? (int?)null : Convert.ToInt32(r.GetValue(6));
            row.RefundedDays = r.IsDBNull(7) ? (decimal?)null : Convert.ToDecimal(r.GetValue(7));
            row.Notes = r.IsDBNull(8) ? null : r.GetString(8);
            row.CreatedAt = r.IsDBNull(9) ? (DateTime?)null : r.GetDateTime(9);
            return row;
        }
    }
}
