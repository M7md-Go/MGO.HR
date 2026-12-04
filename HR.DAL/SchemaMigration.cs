using System;
using System.Collections.Generic;

namespace HR.DAL
{
    /// <summary>
    /// One ordered, idempotent schema migration step executed by the
    /// migration manager (version recorded in the SchemaVersion table).
    /// </summary>
    public class SchemaMigration
    {
        private readonly string[] _statements;

        public SchemaMigration(int version, string description, string[] statements)
        {
            if (version <= 0)
            {
                throw new ArgumentException("\u0631\u0642\u0645 \u0625\u0635\u062f\u0627\u0631 \u0627\u0644\u062a\u0631\u062d\u064a\u0644 \u064a\u062c\u0628 \u0623\u0646 \u064a\u0643\u0648\u0646 \u0639\u062f\u062f\u064b\u0627 \u0645\u0648\u062c\u0628\u064b\u0627.");
            }
            if (string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException("\u0648\u0635\u0641 \u0627\u0644\u062a\u0631\u062d\u064a\u0644 \u0645\u0637\u0644\u0648\u0628.");
            }
            if (statements == null || statements.Length == 0)
            {
                throw new ArgumentException("\u0623\u0648\u0627\u0645\u0631 \u0627\u0644\u062a\u0631\u062d\u064a\u0644 \u0645\u0637\u0644\u0648\u0628\u0629 (\u0642\u0627\u0626\u0645\u0629 \u0623\u0648\u0627\u0645\u0631 SQL).");
            }
            Version = version;
            Description = description.Trim();
            _statements = statements;
        }

        public int Version { get; private set; }
        public string Description { get; private set; }

        public IList<string> Statements
        {
            get { return Array.AsReadOnly(_statements); }
        }
    }

    /// <summary>Result of planning migrations against an applied-versions set.</summary>
    public class MigrationPlan
    {
        public MigrationPlan(List<SchemaMigration> pending, List<int> appliedVersions, List<string> errors)
        {
            Pending = pending;
            AppliedVersions = appliedVersions;
            Errors = errors;
        }

        public List<SchemaMigration> Pending { get; private set; }
        public List<int> AppliedVersions { get; private set; }
        public List<string> Errors { get; private set; }

        public bool IsValid
        {
            get { return Errors.Count == 0; }
        }
    }

    /// <summary>
    /// Pure planning logic for the migration manager: decides which pending
    /// migrations to run, in order, and rejects duplicates, ordering gaps and
    /// a database that is newer than the application. No database access here.
    /// </summary>
    public static class SchemaMigrationPlanner
    {
        public static MigrationPlan Plan(IList<SchemaMigration> availableMigrations, IEnumerable<int> appliedVersions)
        {
            List<SchemaMigration> available = new List<SchemaMigration>();
            if (availableMigrations != null)
            {
                available.AddRange(availableMigrations);
            }
            HashSet<int> applied = new HashSet<int>();
            if (appliedVersions != null)
            {
                foreach (int version in appliedVersions)
                {
                    applied.Add(version);
                }
            }

            List<string> errors = new List<string>();
            HashSet<int> seen = new HashSet<int>();
            int maxAvailable = 0;
            foreach (SchemaMigration migration in available)
            {
                if (!seen.Add(migration.Version))
                {
                    errors.Add("\u062a\u0648\u062c\u062f \u062a\u0631\u062d\u064a\u0644\u0627\u062a \u0645\u0643\u0631\u0631\u0629 \u0628\u0631\u0642\u0645 \u0627\u0644\u0625\u0635\u062f\u0627\u0631 " + migration.Version.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
                }
                if (migration.Version > maxAvailable)
                {
                    maxAvailable = migration.Version;
                }
            }

            foreach (int version in applied)
            {
                if (version > maxAvailable && seen.Count > 0)
                {
                    errors.Add("\u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u0623\u062d\u062f\u062b \u0645\u0646 \u0627\u0644\u062a\u0637\u0628\u064a\u0642 (\u0627\u0644\u0625\u0635\u062f\u0627\u0631 \u0627\u0644\u0645\u0637\u0628\u0642 " + version.ToString(System.Globalization.CultureInfo.InvariantCulture) + " \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f \u0641\u064a \u062a\u0631\u062d\u064a\u0644\u0627\u062a \u0647\u0630\u0627 \u0627\u0644\u0625\u0635\u062f\u0627\u0631 \u0645\u0646 \u0627\u0644\u0628\u0631\u0646\u0627\u0645\u062c).");
                    break;
                }
            }

            List<SchemaMigration> pending = new List<SchemaMigration>();
            foreach (SchemaMigration migration in available)
            {
                if (!applied.Contains(migration.Version) && applied.Count > 0 && migration.Version < MaxApplied(applied))
                {
                    errors.Add("\u062a\u0631\u062a\u064a\u0628 \u0627\u0644\u062a\u0631\u062d\u064a\u0644\u0627\u062a \u063a\u064a\u0631 \u0645\u062a\u0633\u0642: \u0627\u0644\u062a\u0631\u062d\u064a\u0644 \u0631\u0642\u0645 " + migration.Version.ToString(System.Globalization.CultureInfo.InvariantCulture) + " \u0644\u0645 \u064a\u064f\u0637\u0628\u0642 \u0648\u062a\u0648\u062c\u062f \u0625\u0635\u062f\u0627\u0631\u0627\u062a \u0623\u062d\u062f\u062b \u0645\u0637\u0628\u0642\u0629.");
                }
                if (!applied.Contains(migration.Version))
                {
                    pending.Add(migration);
                }
            }
            pending.Sort(delegate(SchemaMigration left, SchemaMigration right)
            {
                return left.Version.CompareTo(right.Version);
            });

            return new MigrationPlan(pending, new List<int>(applied), errors);
        }

        private static int MaxApplied(HashSet<int> applied)
        {
            int max = int.MinValue;
            foreach (int version in applied)
            {
                if (version > max)
                {
                    max = version;
                }
            }
            return max;
        }
    }
}
