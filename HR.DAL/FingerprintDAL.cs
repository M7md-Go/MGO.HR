using System;
using System.Data.Common;
using System.Collections.Generic;
using System.Text;
using HR.Entities;

namespace HR.DAL
{
    /// <summary>
    /// Raw fingerprint logs (rule 9): FingerprintLogs keeps every punch exactly
    /// as the device delivered it (enroll code, time, in/out flag, source
    /// device); EmployeeId is a resolved link that stays NULL while the enroll
    /// code has no employee, so no record is ever lost. Deduplication relies on
    /// the UQ_Log unique constraint (EmployeeId, LogTime, InOutFlag) plus a
    /// prefilter set built in the same key format (BuildKey).
    /// </summary>
    public static class FingerprintDAL
    {
        /// <summary>
        /// Dedup key identical for EmployeeId-mapped rows (UQ_Log domain) and
        /// for unmapped rows (EmployeeId NULL, matched by EmpDevCode instead).
        /// </summary>
        public static string BuildKey(int? employeeId, string enrollCode, DateTime logTime, int? inOutFlag)
        {
            return (employeeId != null ? employeeId.Value : -1)
                + "|" + (employeeId == null ? (enrollCode ?? string.Empty) : string.Empty)
                + "|" + logTime.Ticks + "|" + (inOutFlag ?? 0);
        }

        /// <summary>Existing keys inside a time window (the download batch range).</summary>
        public static HashSet<string> LoadExistingKeys(DateTime fromTime, DateTime toTime)
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            using (DbConnection connection = Db.CreateConnection())
            using (DbCommand command = connection.CreateCommand())
            {
                Db.SetCommandText(command, "SELECT EmployeeId, EmpDevCode, LogTime, InOutFlag FROM FingerprintLogs WHERE LogTime >= ? AND LogTime <= ?");
                Db.Add(command, Db.PDate(fromTime));
                Db.Add(command, Db.PDate(toTime));
                using (DbDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int? employeeId = reader.IsDBNull(0) ? (int?)null : reader.GetInt32(0);
                        string enrollCode = reader.IsDBNull(1) ? null : reader.GetString(1);
                        DateTime logTime = reader.GetDateTime(2);
                        int? inOutFlag = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3);
                        keys.Add(BuildKey(employeeId, enrollCode, logTime, inOutFlag));
                    }
                }
            }
            return keys;
        }

        public static int InsertLogs(int deviceId, List<FingerprintLog> logs)
        {
            return InsertLogsCore(logs, deviceId);
        }

        /// <summary>
        /// Insert path for file imports: rows carry DeviceId = NULL (the
        /// source is the file named in SourceFile, not a device) and are
        /// pre-filtered against UQ_Log keys, so the same race-safe rollback
        /// + per-row retry applies.
        /// </summary>
        public static int InsertImportedLogs(List<FingerprintLog> logs)
        {
            return InsertLogsCore(logs, null);
        }

        /// <summary>
        /// Inserts new logs inside one transaction (bulk path). When the batch
        /// fails (typically a duplicate that raced another workstation), the
        /// transaction is rolled back and every row is retried after an exact
        /// existence check, so one bad row never loses the rest of the batch.
        /// Rows with their own DeviceId keep it; otherwise fallbackDeviceId
        /// applies, and a null fallback stores DeviceId = NULL (file import).
        /// </summary>
        private static int InsertLogsCore(List<FingerprintLog> logs, int? fallbackDeviceId)
        {
            int inserted = 0;
            using (DbConnection connection = Db.CreateConnection())
            using (DbTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    using (DbCommand command = connection.CreateCommand())
                    {
                        command.Transaction = transaction;
                        Db.SetCommandText(command, "INSERT INTO FingerprintLogs (DeviceId, EmployeeId, EmpDevCode, LogTime, InOutFlag, SourceFile, CreatedAt) " +
                            "VALUES (?, ?, ?, ?, ?, ?, Now())");
                        DbParameter deviceParameter = Db.Add(command, Db.P(fallbackDeviceId ?? 0));
                        DbParameter employeeParameter = Db.Add(command, Db.PNullableId(null));
                        DbParameter enrollParameter = Db.Add(command, Db.P("x"));
                        DbParameter timeParameter = Db.Add(command, Db.PDate(DateTime.Now));
                        DbParameter flagParameter = Db.Add(command, Db.P(0));
                        DbParameter sourceParameter = Db.Add(command, Db.P("x"));
                        foreach (FingerprintLog logEntry in logs)
                        {
                            if (logEntry.DeviceId != null)
                            {
                                deviceParameter.Value = logEntry.DeviceId.Value;
                            }
                            else if (fallbackDeviceId != null)
                            {
                                deviceParameter.Value = fallbackDeviceId.Value;
                            }
                            else
                            {
                                deviceParameter.Value = DBNull.Value;
                            }
                            employeeParameter.Value = logEntry.EmployeeId != null
                                ? (object)logEntry.EmployeeId.Value
                                : DBNull.Value;
                            enrollParameter.Value = (object)(logEntry.EmpDevCode ?? string.Empty);
                            timeParameter.Value = logEntry.LogTime != null ? (object)logEntry.LogTime.Value : DateTime.Now;
                            flagParameter.Value = (object)(logEntry.InOutFlag ?? 0);
                            sourceParameter.Value = (object)(logEntry.SourceFile ?? string.Empty);
                            command.ExecuteNonQuery();
                            inserted++;
                        }
                    }
                    transaction.Commit();
                    return inserted;
                }
                catch (DbException)
                {
                    transaction.Rollback();
                }
            }
            foreach (FingerprintLog logEntry in logs)
            {
                if (LogExists(logEntry))
                {
                    continue;
                }
                inserted += RowInsert(logEntry, fallbackDeviceId);
            }
            return inserted;
        }

        private static bool LogExists(FingerprintLog logEntry)
        {
            long count = Db.Count(
                "SELECT COUNT(*) FROM FingerprintLogs " +
                "WHERE ((EmployeeId = ? AND EmpDevCode = ?) OR (EmployeeId IS NULL AND EmpDevCode = ?)) " +
                "AND LogTime = ? AND InOutFlag = ?",
                Db.PNullableId(logEntry.EmployeeId),
                Db.P(logEntry.EmpDevCode ?? string.Empty),
                Db.P(logEntry.EmpDevCode ?? string.Empty),
                Db.PDateRequired(logEntry.LogTime),
                Db.P(logEntry.InOutFlag ?? 0));
            return count > 0;
        }

        private static int RowInsert(FingerprintLog logEntry, int? fallbackDeviceId)
        {
            Db.ExecuteNonQuery(
                "INSERT INTO FingerprintLogs (DeviceId, EmployeeId, EmpDevCode, LogTime, InOutFlag, SourceFile, CreatedAt) " +
                "VALUES (?, ?, ?, ?, ?, ?, Now())",
                Db.PNullableId(logEntry.DeviceId != null ? (int?)logEntry.DeviceId.Value : fallbackDeviceId),
                Db.PNullableId(logEntry.EmployeeId),
                Db.P(logEntry.EmpDevCode ?? string.Empty),
                Db.PDateRequired(logEntry.LogTime),
                Db.P(logEntry.InOutFlag ?? 0),
                Db.P(logEntry.SourceFile ?? string.Empty));
            return 1;
        }

        /// <summary>Raw-log browser rows (joined with employee and device names).</summary>
        public static List<FingerprintLogView> SearchLogs(int? deviceId, int? employeeId,
            DateTime? fromTime, DateTime? toTime, int maxRows)
        {
            return SearchLogs(deviceId, employeeId, fromTime, toTime, maxRows, false);
        }

        /// <summary>Browser rows with an optional manual-entry-only filter —
        /// the follow-up view over manually entered punches.</summary>
        public static List<FingerprintLogView> SearchLogs(int? deviceId, int? employeeId,
            DateTime? fromTime, DateTime? toTime, int maxRows, bool manualOnly)
        {
            StringBuilder sql = new StringBuilder(
                "SELECT TOP " + maxRows + " l.LogId, l.DeviceId, d.DeviceName, l.EmployeeId, l.EmpDevCode, " +
                "e.EmployeeCode, e.FullNameAr, l.LogTime, l.InOutFlag, l.SourceFile, l.CreatedAt " +
                "FROM (FingerprintLogs l LEFT JOIN Employees e ON l.EmployeeId = e.EmployeeId) " +
                "LEFT JOIN Devices d ON l.DeviceId = d.DeviceId " +
                "WHERE 1 = 1");
            List<DbParameter> parameters = new List<DbParameter>();
            if (deviceId != null)
            {
                sql.Append(" AND l.DeviceId = ?");
                parameters.Add(Db.P(deviceId.Value));
            }
            if (employeeId != null)
            {
                sql.Append(" AND l.EmployeeId = ?");
                parameters.Add(Db.P(employeeId.Value));
            }
            if (fromTime != null)
            {
                sql.Append(" AND l.LogTime >= ?");
                parameters.Add(Db.PDate(fromTime.Value));
            }
            if (toTime != null)
            {
                sql.Append(" AND l.LogTime <= ?");
                parameters.Add(Db.PDate(toTime.Value));
            }
            if (manualOnly)
            {
                sql.Append(" AND l.SourceFile = ?");
                parameters.Add(Db.P(ManualSource));
            }
            sql.Append(" ORDER BY l.LogTime DESC, l.LogId DESC");
            return Db.ReadList(sql.ToString(), MapLogView, parameters.ToArray());
        }

        private static FingerprintLogView MapLogView(DbDataReader reader)
        {
            FingerprintLogView view = new FingerprintLogView();
            view.LogId = reader.GetInt32(0);
            view.DeviceId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1);
            view.DeviceName = reader.IsDBNull(2) ? null : reader.GetString(2);
            view.EmployeeId = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3);
            view.EmpDevCode = reader.IsDBNull(4) ? null : reader.GetString(4);
            view.EmployeeCode = reader.IsDBNull(5) ? null : reader.GetString(5);
            view.EmployeeName = reader.IsDBNull(6) ? null : reader.GetString(6);
            view.LogTime = reader.IsDBNull(7) ? (DateTime?)null : reader.GetDateTime(7);
            view.InOutFlag = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8);
            view.SourceFile = reader.IsDBNull(9) ? null : reader.GetString(9);
            view.CreatedAt = reader.IsDBNull(10) ? (DateTime?)null : reader.GetDateTime(10);
            return view;
        }

        /// <summary>Mapped punches inside a window for the attendance engine (unmapped rows cannot feed calculations).</summary>
        public static List<FingerprintLog> LoadMappedLogs(DateTime fromTime, DateTime toTime)
        {
            return Db.ReadList<FingerprintLog>(
                "SELECT LogId, DeviceId, EmployeeId, EmpDevCode, LogTime, InOutFlag, SourceFile, CreatedAt " +
                "FROM FingerprintLogs WHERE EmployeeId IS NOT NULL AND LogTime >= ? AND LogTime <= ? " +
                "ORDER BY EmployeeId, LogTime",
                delegate(DbDataReader r)
                {
                    FingerprintLog row = new FingerprintLog();
                    row.LogId = r.GetInt32(0);
                    row.DeviceId = r.IsDBNull(1) ? (int?)null : r.GetInt32(1);
                    row.EmployeeId = r.IsDBNull(2) ? (int?)null : r.GetInt32(2);
                    row.EmpDevCode = r.IsDBNull(3) ? null : r.GetString(3);
                    row.LogTime = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4);
                    row.InOutFlag = r.IsDBNull(5) ? (int?)null : r.GetInt32(5);
                    row.SourceFile = r.IsDBNull(6) ? null : r.GetString(6);
                    row.CreatedAt = r.IsDBNull(7) ? (DateTime?)null : r.GetDateTime(7);
                    return row;
                },
                Db.PDate(fromTime), Db.PDate(toTime));
        }

        /// <summary>Number of log rows recorded from one device.</summary>
        public static long CountByDevice(int deviceId)
        {
            return Db.Count("SELECT COUNT(*) FROM FingerprintLogs WHERE DeviceId = ?", Db.P(deviceId));
        }

        /// <summary>Source marker for manually entered punches (approved by an
        /// authorized decision in the system). The engine consumes them like any
        /// other punch; screens use the marker to show them as manual entry.</summary>
        public const string ManualSource = "MANUAL";

        /// <summary>Inserts a manually entered punch (DeviceId NULL, SourceFile =
        /// MANUAL). Returns false when an identical record (employee, time, flag)
        /// already exists — the UQ_Log semantics apply to manual entry too.</summary>
        public static bool InsertManualLog(int employeeId, string empDevCode, DateTime logTime, int inOutFlag)
        {
            FingerprintLog entry = new FingerprintLog();
            entry.EmployeeId = employeeId;
            entry.EmpDevCode = empDevCode;
            entry.LogTime = logTime;
            entry.InOutFlag = inOutFlag;
            if (LogExists(entry))
            {
                return false;
            }
            entry.SourceFile = ManualSource;
            return RowInsert(entry, null) == 1;
        }
    }
}
