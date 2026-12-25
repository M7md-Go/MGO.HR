using System;
using System.Collections.Generic;
using HR.Entities;
using System.Data.Common;

namespace HR.DAL
{
    /// <summary>Persistence for part-time employment periods (rule 11.2).
    /// Historical periods are never deleted - a wrong period is superseded by
    /// an updated row and the entitlement recomputation is documented.</summary>
    public static class PartTimeDAL
    {
        public static List<PartTimePeriod> ListByEmployee(int employeeId)
        {
            return Db.ReadList(
                "SELECT PeriodId, EmployeeId, StartDate, EndDate, WorkRatio, SalaryRatio, " +
                "OrdinaryRatio, CasualRatio, DecisionNo, Notes, CreatedBy, CreatedAt " +
                "FROM PartTimePeriods WHERE EmployeeId = ? ORDER BY StartDate",
                Map, Db.P(employeeId));
        }

        /// <summary>Periods overlapping a fiscal window (for entitlement computation).</summary>
        public static List<PartTimePeriod> ListOverlapping(int employeeId, DateTime from, DateTime to)
        {
            return Db.ReadList(
                "SELECT PeriodId, EmployeeId, StartDate, EndDate, WorkRatio, SalaryRatio, " +
                "OrdinaryRatio, CasualRatio, DecisionNo, Notes, CreatedBy, CreatedAt " +
                "FROM PartTimePeriods WHERE EmployeeId = ? AND StartDate <= ? AND EndDate >= ? " +
                "ORDER BY StartDate",
                Map, Db.P(employeeId), Db.PDate(to), Db.PDate(from));
        }

        public static int Insert(PartTimePeriod period)
        {
            return Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                using (DbCommand command = Db.CreateCommand(
                    "INSERT INTO PartTimePeriods (EmployeeId, StartDate, EndDate, WorkRatio, SalaryRatio, " +
                    "OrdinaryRatio, CasualRatio, DecisionNo, Notes, CreatedBy, CreatedAt) " +
                    "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, Now())",
                    connection, transaction))
                {
                    Db.Add(command, Db.P(period.EmployeeId ?? 0));
                    Db.Add(command, Db.PDateRequired(period.StartDate));
                    Db.Add(command, Db.PDateRequired(period.EndDate));
                    Db.Add(command, Db.P(period.WorkRatio ?? 0.65m));
                    Db.Add(command, Db.P(period.SalaryRatio ?? 0.65m));
                    Db.Add(command, Db.P(period.OrdinaryRatio ?? 0.65m));
                    Db.Add(command, Db.P(period.CasualRatio ?? 0.65m));
                    Db.Add(command, Db.P(period.DecisionNo ?? string.Empty));
                    Db.Add(command, Db.P(period.Notes ?? string.Empty));
                    Db.Add(command, Db.PNullableId(period.CreatedBy));
                    command.ExecuteNonQuery();
                }
                using (DbCommand identity = Db.CreateCommand("SELECT @@IDENTITY", connection, transaction))
                {
                    return Convert.ToInt32(identity.ExecuteScalar());
                }
            });
        }

        public static void Update(int periodId, PartTimePeriod period)
        {
            Db.ExecuteNonQuery(
                "UPDATE PartTimePeriods SET StartDate = ?, EndDate = ?, WorkRatio = ?, SalaryRatio = ?, " +
                "OrdinaryRatio = ?, CasualRatio = ?, DecisionNo = ?, Notes = ? WHERE PeriodId = ?",
                Db.PDateRequired(period.StartDate), Db.PDateRequired(period.EndDate),
                Db.P(period.WorkRatio ?? 0.65m), Db.P(period.SalaryRatio ?? 0.65m),
                Db.P(period.OrdinaryRatio ?? 0.65m), Db.P(period.CasualRatio ?? 0.65m),
                Db.P(period.DecisionNo ?? string.Empty), Db.P(period.Notes ?? string.Empty),
                Db.P(periodId));
        }

        private static PartTimePeriod Map(DbDataReader r)
        {
            PartTimePeriod row = new PartTimePeriod();
            row.PeriodId = Convert.ToInt32(r.GetValue(0));
            row.EmployeeId = Convert.ToInt32(r.GetValue(1));
            row.StartDate = r.IsDBNull(2) ? (DateTime?)null : r.GetDateTime(2);
            row.EndDate = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3);
            row.WorkRatio = r.IsDBNull(4) ? (decimal?)null : Convert.ToDecimal(r.GetValue(4));
            row.SalaryRatio = r.IsDBNull(5) ? (decimal?)null : Convert.ToDecimal(r.GetValue(5));
            row.OrdinaryRatio = r.IsDBNull(6) ? (decimal?)null : Convert.ToDecimal(r.GetValue(6));
            row.CasualRatio = r.IsDBNull(7) ? (decimal?)null : Convert.ToDecimal(r.GetValue(7));
            row.DecisionNo = r.IsDBNull(8) ? null : r.GetString(8);
            row.Notes = r.IsDBNull(9) ? null : r.GetString(9);
            row.CreatedBy = r.IsDBNull(10) ? (int?)null : Convert.ToInt32(r.GetValue(10));
            row.CreatedAt = r.IsDBNull(11) ? (DateTime?)null : r.GetDateTime(11);
            return row;
        }
    }
}
