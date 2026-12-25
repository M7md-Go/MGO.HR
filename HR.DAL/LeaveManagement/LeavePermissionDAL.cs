using System;
using System.Collections.Generic;
using HR.Entities;
using System.Data.Common;

namespace HR.DAL
{
    /// <summary>Persistence for hourly permissions (rule 12).</summary>
    public static class LeavePermissionDAL
    {
        public static List<LeavePermission> ListByMonth(int employeeId, int year, int month)
        {
            DateTime from = new DateTime(year, month, 1);
            DateTime to = from.AddMonths(1).AddDays(-1);
            return List(employeeId, from, to, 500);
        }

        public static List<LeavePermission> List(int? employeeId, DateTime? from, DateTime? to, int maxRows)
        {
            string sql =
                "SELECT TOP " + maxRows + " p.PermissionId, p.EmployeeId, e.FullNameAr, p.PermissionDate, p.Hours, p.Reason, " +
                "p.Status, p.ApprovedBy, p.DeductMode, p.DeductedDays, p.CreatedBy, p.CreatedAt " +
                "FROM (LeavePermissions p LEFT JOIN Employees e ON p.EmployeeId = e.EmployeeId) WHERE 1 = 1";
            List<DbParameter> parameters = new List<DbParameter>();
            if (employeeId != null)
            {
                sql += " AND p.EmployeeId = ?";
                parameters.Add(Db.PNullableId(employeeId));
            }
            if (from != null)
            {
                sql += " AND PermissionDate >= ?";
                parameters.Add(Db.PDate(from));
            }
            if (to != null)
            {
                sql += " AND PermissionDate <= ?";
                parameters.Add(Db.PDate(to));
            }
            sql += " ORDER BY PermissionDate DESC, PermissionId DESC";
            return Db.ReadList(sql, Map, parameters.ToArray());
        }

        public static LeavePermission GetById(int permissionId)
        {
            List<LeavePermission> rows = Db.ReadList(
                "SELECT p.PermissionId, p.EmployeeId, e.FullNameAr, p.PermissionDate, p.Hours, p.Reason, " +
                "p.Status, p.ApprovedBy, p.DeductMode, p.DeductedDays, p.CreatedBy, p.CreatedAt " +
                "FROM (LeavePermissions p LEFT JOIN Employees e ON p.EmployeeId = e.EmployeeId) " +
                "WHERE p.PermissionId = ?", Map, Db.P(permissionId));
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <summary>Inserts a permission and enforces the monthly count cap inside the transaction.</summary>
        public static int Insert(LeavePermission permission, int maxPerMonth)
        {
            return Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                if (maxPerMonth > 0 && permission.PermissionDate != null)
                {
                    DateTime from = permission.PermissionDate.Value.Date;
                    DateTime to = from.AddDays(-from.Day).AddMonths(1); // exclusive first of next month
                    using (DbCommand count = Db.CreateCommand(
                        "SELECT COUNT(*) FROM LeavePermissions WHERE EmployeeId = ? " +
                        "AND PermissionDate >= ? AND PermissionDate < ? AND Status <> 'Rejected'",
                        connection, transaction))
                    {
                        Db.Add(count, Db.P(permission.EmployeeId ?? 0));
                        Db.Add(count, Db.PDate(from));
                        Db.Add(count, Db.PDate(to));
                        if (Convert.ToInt32(count.ExecuteScalar()) >= maxPerMonth)
                        {
                            throw new InvalidOperationException(
                                "تم بلوغ الحد الأقصى للأذونات الشهرية (" + maxPerMonth + ").");
                        }
                    }
                }
                using (DbCommand command = Db.CreateCommand(
                    "INSERT INTO LeavePermissions (EmployeeId, PermissionDate, Hours, Reason, Status, " +
                    "DeductMode, DeductedDays, CreatedBy, CreatedAt) " +
                    "VALUES (?, ?, ?, ?, ?, ?, ?, ?, Now())",
                    connection, transaction))
                {
                    Db.Add(command, Db.P(permission.EmployeeId ?? 0));
                    Db.Add(command, Db.PDateRequired(permission.PermissionDate));
                    Db.Add(command, Db.P(permission.Hours ?? 0m));
                    Db.Add(command, Db.P(permission.Reason ?? string.Empty));
                    Db.Add(command, Db.P(permission.Status ?? "Pending"));
                    Db.Add(command, Db.P(permission.DeductMode ?? "B"));
                    Db.Add(command, Db.P(permission.DeductedDays ?? 0m));
                    Db.Add(command, Db.PNullableId(permission.CreatedBy));
                    command.ExecuteNonQuery();
                }
                using (DbCommand identity = Db.CreateCommand("SELECT @@IDENTITY", connection, transaction))
                {
                    return Convert.ToInt32(identity.ExecuteScalar());
                }
            });
        }

        public static void SetStatus(int permissionId, string status, int? approvedBy, decimal? deductedDays)
        {
            Db.ExecuteNonQuery(
                "UPDATE LeavePermissions SET Status = ?, ApprovedBy = ?, DeductedDays = ? WHERE PermissionId = ?",
                Db.P(status ?? string.Empty), Db.PNullableId(approvedBy),
                Db.P(deductedDays ?? 0m), Db.P(permissionId));
        }

        private static LeavePermission Map(DbDataReader r)
        {
            LeavePermission row = new LeavePermission();
            row.PermissionId = Convert.ToInt32(r.GetValue(0));
            row.EmployeeId = Convert.ToInt32(r.GetValue(1));
            row.EmployeeName = r.IsDBNull(2) ? null : r.GetString(2);
            row.PermissionDate = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3);
            row.Hours = r.IsDBNull(4) ? (decimal?)null : Convert.ToDecimal(r.GetValue(4));
            row.Reason = r.IsDBNull(5) ? null : r.GetString(5);
            row.Status = r.IsDBNull(6) ? null : r.GetString(6);
            row.ApprovedBy = r.IsDBNull(7) ? (int?)null : Convert.ToInt32(r.GetValue(7));
            row.DeductMode = r.IsDBNull(8) ? null : r.GetString(8);
            row.DeductedDays = r.IsDBNull(9) ? (decimal?)null : Convert.ToDecimal(r.GetValue(9));
            row.CreatedBy = r.IsDBNull(10) ? (int?)null : Convert.ToInt32(r.GetValue(10));
            row.CreatedAt = r.IsDBNull(11) ? (DateTime?)null : r.GetDateTime(11);
            return row;
        }
    }
}
