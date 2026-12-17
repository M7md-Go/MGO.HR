using System;
using System.Collections.Generic;
using HR.Entities;
using System.Data.Common;

namespace HR.DAL
{
    /// <summary>Persistence for leave policy versions (rule 22.1). Each row
    /// stores the full serialized policy text so past decisions remain
    /// reproducible; changing a policy never re-applies it to history.</summary>
    public static class LeavePolicyVersionDAL
    {
        public static List<LeavePolicyVersionRecord> List(int maxRows)
        {
            return Db.ReadList(
                "SELECT TOP " + maxRows + " VersionId, VersionCode, EffectiveFrom, PolicyText, CreatedBy, CreatedAt, Notes " +
                "FROM LeavePolicyVersions ORDER BY VersionId DESC",
                Map);
        }

        public static LeavePolicyVersionRecord GetLatest()
        {
            List<LeavePolicyVersionRecord> rows = List(1);
            return rows.Count > 0 ? rows[0] : null;
        }

        public static int Insert(LeavePolicyVersionRecord record)
        {
            return Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                using (DbCommand command = Db.CreateCommand(
                    "INSERT INTO LeavePolicyVersions (VersionCode, EffectiveFrom, PolicyText, CreatedBy, CreatedAt, Notes) " +
                    "VALUES (?, ?, ?, ?, Now(), ?)",
                    connection, transaction))
                {
                    Db.Add(command, Db.P(record.VersionCode ?? string.Empty));
                    Db.Add(command, Db.PDate(record.EffectiveFrom));
                    Db.Add(command, Db.P(record.PolicyText ?? string.Empty));
                    Db.Add(command, Db.PNullableId(record.CreatedBy));
                    Db.Add(command, Db.P(record.Notes ?? string.Empty));
                    command.ExecuteNonQuery();
                }
                using (DbCommand identity = Db.CreateCommand("SELECT @@IDENTITY", connection, transaction))
                {
                    return Convert.ToInt32(identity.ExecuteScalar());
                }
            });
        }

        private static LeavePolicyVersionRecord Map(DbDataReader r)
        {
            LeavePolicyVersionRecord row = new LeavePolicyVersionRecord();
            row.VersionId = Convert.ToInt32(r.GetValue(0));
            row.VersionCode = r.IsDBNull(1) ? null : r.GetString(1);
            row.EffectiveFrom = r.IsDBNull(2) ? (DateTime?)null : r.GetDateTime(2);
            row.PolicyText = r.IsDBNull(3) ? null : r.GetString(3);
            row.CreatedBy = r.IsDBNull(4) ? (int?)null : Convert.ToInt32(r.GetValue(4));
            row.CreatedAt = r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5);
            row.Notes = r.IsDBNull(6) ? null : r.GetString(6);
            return row;
        }
    }
}
