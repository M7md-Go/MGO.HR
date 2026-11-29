using System;
using System.Collections.Generic;
using System.Data.Common;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.DAL
{
    /// <summary>
    /// Executes schema migrations recorded in the SchemaVersion table on the
    /// active engine. Each pending migration runs in its own transaction
    /// together with its version row, so a failure leaves the database on the
    /// previous version; re-running the same migrations is a no-op.
    /// </summary>
    public class SchemaMigrationRunner : IDatabaseMigrationService
    {
        private readonly IDatabaseProvider _provider;

        public SchemaMigrationRunner(IDatabaseProvider provider)
        {
            if (provider == null)
            {
                throw new ArgumentNullException("provider");
            }
            _provider = provider;
        }

        public List<int> GetAppliedVersions()
        {
            _provider.EnsureSchemaVersionTable();
            List<int> versions = new List<int>();
            using (DbConnection connection = _provider.CreateOpenConnection())
            using (DbCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT VersionNum FROM SchemaVersion ORDER BY VersionNum";
                using (DbDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        versions.Add(reader.GetInt32(0));
                    }
                }
            }
            return versions;
        }

        public MigrationPlan BuildPlan(IList<SchemaMigration> availableMigrations)
        {
            return SchemaMigrationPlanner.Plan(availableMigrations, GetAppliedVersions());
        }

        public void ApplyPending(IList<SchemaMigration> availableMigrations)
        {
            MigrationPlan plan = BuildPlan(availableMigrations);
            if (!plan.IsValid)
            {
                throw new InvalidOperationException(
                    "\u062a\u0639\u0630\u0651\u0631 \u062a\u0646\u0641\u064a\u0630 \u0627\u0644\u062a\u0631\u062d\u064a\u0644\u0627\u062a: " + string.Join(" ", plan.Errors.ToArray()));
            }
            foreach (SchemaMigration migration in plan.Pending)
            {
                using (DbConnection connection = _provider.CreateOpenConnection())
                using (DbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        foreach (string statement in migration.Statements)
                        {
                            Execute(connection, transaction, statement);
                        }
                        RecordVersion(connection, transaction, migration);
                        transaction.Commit();
                        Logger.LogInfo("SchemaMigration",
                            "Migration " + migration.Version.ToString(System.Globalization.CultureInfo.InvariantCulture)
                            + " applied: " + migration.Description);
                    }
                    catch (Exception)
                    {
                        try
                        {
                            transaction.Rollback();
                        }
                        catch (Exception)
                        {
                        }
                        throw;
                    }
                }
            }
        }

        private static void Execute(DbConnection connection, DbTransaction transaction, string statement)
        {
            using (DbCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = statement;
                command.ExecuteNonQuery();
            }
        }

        private void RecordVersion(DbConnection connection, DbTransaction transaction, SchemaMigration migration)
        {
            using (DbCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "INSERT INTO SchemaVersion (VersionNum, AppliedAt, AppliedBy, Description) VALUES ("
                    + _provider.Dialect.ParameterPlaceholder(0) + ", "
                    + _provider.Dialect.NowFunction + ", "
                    + _provider.Dialect.ParameterPlaceholder(1) + ", "
                    + _provider.Dialect.ParameterPlaceholder(2) + ")";
                DbParameter versionParameter = command.CreateParameter();
                versionParameter.ParameterName = "@VersionNum";
                versionParameter.Value = migration.Version;
                command.Parameters.Add(versionParameter);

                object appliedBy = AppContext.CurrentUser != null
                    ? (object)AppContext.CurrentUser.Username
                    : DBNull.Value;
                DbParameter appliedByParameter = command.CreateParameter();
                appliedByParameter.ParameterName = "@AppliedBy";
                appliedByParameter.Value = appliedBy;
                command.Parameters.Add(appliedByParameter);

                DbParameter descriptionParameter = command.CreateParameter();
                descriptionParameter.ParameterName = "@Description";
                descriptionParameter.Value = migration.Description;
                command.Parameters.Add(descriptionParameter);

                command.ExecuteNonQuery();
            }
        }
    }
}
