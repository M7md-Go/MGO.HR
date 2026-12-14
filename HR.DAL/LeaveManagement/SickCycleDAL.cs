using System;
using System.Collections.Generic;
using HR.Entities;
using System.Data.Common;

namespace HR.DAL
{
    /// <summary>Persistence for sick-leave cycles and their consumption
    /// chunks (rules 9.3/9.5). Cycles are keyed by (EmployeeId, CycleStart)
    /// and never re-created for the same window.</summary>
    public static class SickCycleDAL
    {
        public static List<SickCycleRecord> ListByEmployee(int employeeId)
        {
            return Db.ReadList(
                "SELECT CycleId, EmployeeId, FirstWorkDate, CycleStart, CycleEnd, CycleYears, CreatedAt " +
                "FROM SickCycles WHERE EmployeeId = ? ORDER BY CycleStart",
                delegate(DbDataReader r)
                {
                    SickCycleRecord row = new SickCycleRecord();
                    row.CycleId = Convert.ToInt32(r.GetValue(0));
                    row.EmployeeId = Convert.ToInt32(r.GetValue(1));
                    row.FirstWorkDate = r.IsDBNull(2) ? (DateTime?)null : r.GetDateTime(2);
                    row.CycleStart = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3);
                    row.CycleEnd = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4);
                    row.CycleYears = r.IsDBNull(5) ? (int?)null : Convert.ToInt32(r.GetValue(5));
                    row.CreatedAt = r.IsDBNull(6) ? (DateTime?)null : r.GetDateTime(6);
                    return row;
                }, Db.P(employeeId));
        }

        /// <summary>Inserts a cycle when its (EmployeeId, CycleStart) window is new; returns the CycleId, or -1 when it already exists.</summary>
        public static int InsertIfAbsent(SickCycleRecord cycle)
        {
            return Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                using (DbCommand exists = Db.CreateCommand(
                    "SELECT COUNT(*) FROM SickCycles WHERE EmployeeId = ? AND CycleStart = ?",
                    connection, transaction))
                {
                    Db.Add(exists, Db.P(cycle.EmployeeId ?? 0));
                    Db.Add(exists, Db.PDateRequired(cycle.CycleStart));
                    if (Convert.ToInt32(exists.ExecuteScalar()) > 0)
                    {
                        return -1;
                    }
                }
                using (DbCommand command = Db.CreateCommand(
                    "INSERT INTO SickCycles (EmployeeId, FirstWorkDate, CycleStart, CycleEnd, CycleYears, CreatedAt) " +
                    "VALUES (?, ?, ?, ?, ?, Now())",
                    connection, transaction))
                {
                    Db.Add(command, Db.P(cycle.EmployeeId ?? 0));
                    Db.Add(command, Db.PDateRequired(cycle.FirstWorkDate));
                    Db.Add(command, Db.PDateRequired(cycle.CycleStart));
                    Db.Add(command, Db.PDateRequired(cycle.CycleEnd));
                    Db.Add(command, Db.P(cycle.CycleYears ?? 3));
                    command.ExecuteNonQuery();
                }
                using (DbCommand identity = Db.CreateCommand("SELECT @@IDENTITY", connection, transaction))
                {
                    return Convert.ToInt32(identity.ExecuteScalar());
                }
            });
        }

        public static SickCycleRecord GetById(int cycleId)
        {
            List<SickCycleRecord> rows = Db.ReadList(
                "SELECT CycleId, EmployeeId, FirstWorkDate, CycleStart, CycleEnd, CycleYears, CreatedAt " +
                "FROM SickCycles WHERE CycleId = ?",
                delegate(DbDataReader r)
                {
                    SickCycleRecord row = new SickCycleRecord();
                    row.CycleId = Convert.ToInt32(r.GetValue(0));
                    row.EmployeeId = Convert.ToInt32(r.GetValue(1));
                    row.FirstWorkDate = r.IsDBNull(2) ? (DateTime?)null : r.GetDateTime(2);
                    row.CycleStart = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3);
                    row.CycleEnd = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4);
                    row.CycleYears = r.IsDBNull(5) ? (int?)null : Convert.ToInt32(r.GetValue(5));
                    row.CreatedAt = r.IsDBNull(6) ? (DateTime?)null : r.GetDateTime(6);
                    return row;
                }, Db.P(cycleId));
            return rows.Count > 0 ? rows[0] : null;
        }

        public static List<SickConsumptionRecord> ListConsumptions(int cycleId)
        {
            return Db.ReadList(
                "SELECT ConsumptionId, CycleId, LeaveId, FromDate, ToDate, Slab1Days, Slab2Days, Slab3Days, CreatedAt " +
                "FROM SickConsumptions WHERE CycleId = ? ORDER BY FromDate",
                delegate(DbDataReader r)
                {
                    SickConsumptionRecord row = new SickConsumptionRecord();
                    row.ConsumptionId = Convert.ToInt32(r.GetValue(0));
                    row.CycleId = Convert.ToInt32(r.GetValue(1));
                    row.LeaveId = r.IsDBNull(2) ? (int?)null : Convert.ToInt32(r.GetValue(2));
                    row.FromDate = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3);
                    row.ToDate = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4);
                    row.Slab1Days = r.IsDBNull(5) ? (decimal?)null : Convert.ToDecimal(r.GetValue(5));
                    row.Slab2Days = r.IsDBNull(6) ? (decimal?)null : Convert.ToDecimal(r.GetValue(6));
                    row.Slab3Days = r.IsDBNull(7) ? (decimal?)null : Convert.ToDecimal(r.GetValue(7));
                    row.CreatedAt = r.IsDBNull(8) ? (DateTime?)null : r.GetDateTime(8);
                    return row;
                }, Db.P(cycleId));
        }

        /// <summary>Deletes every consumption chunk recorded for one leave
        /// request; returns the number of removed rows (0 when the leave was
        /// never registered). Used only by the owner-approved posting-cancel
        /// reversal.</summary>
        public static int DeleteConsumptionsByLeave(int leaveId)
        {
            return Db.ExecuteNonQuery(
                "DELETE FROM SickConsumptions WHERE LeaveId = ?",
                Db.P(leaveId));
        }

        public static void InsertConsumption(SickConsumptionRecord record)
        {
            Db.ExecuteNonQuery(
                "INSERT INTO SickConsumptions (CycleId, LeaveId, FromDate, ToDate, Slab1Days, Slab2Days, Slab3Days, CreatedAt) " +
                "VALUES (?, ?, ?, ?, ?, ?, ?, Now())",
                Db.P(record.CycleId ?? 0), Db.PNullableId(record.LeaveId),
                Db.PDate(record.FromDate), Db.PDate(record.ToDate),
                Db.P(record.Slab1Days ?? 0m), Db.P(record.Slab2Days ?? 0m), Db.P(record.Slab3Days ?? 0m));
        }
    }
}
