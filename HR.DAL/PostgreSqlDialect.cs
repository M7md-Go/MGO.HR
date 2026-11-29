using System;
using System.Globalization;

namespace HR.DAL
{
    /// <summary>
    /// PostgreSQL SQL dialect. Never emits Access/Jet-specific constructs.
    /// The Npgsql assembly itself is loaded at runtime via DbProviderFactories,
    /// so this class has no compile-time dependency on any Npgsql version.
    /// </summary>
    public class PostgreSqlDialect : IDatabaseDialect
    {
        public string ProviderName
        {
            get { return "Npgsql"; }
        }

        public string NowFunction
        {
            get { return "now()"; }
        }

        public string IdentitySelect()
        {
            return "SELECT LASTVAL()";
        }

        public string ApplyLimit(string selectSql, int limit)
        {
            if (string.IsNullOrWhiteSpace(selectSql))
            {
                throw new ArgumentException("\u0627\u0633\u062a\u0639\u0644\u0627\u0645 SQL \u0645\u0637\u0644\u0648\u0628.");
            }
            if (limit < 1)
            {
                throw new ArgumentException("\u0639\u062f\u062f \u0627\u0644\u0635\u0641\u0648\u0641 \u0627\u0644\u0645\u0637\u0644\u0648\u0628 \u064a\u062c\u0628 \u0623\u0646 \u064a\u0643\u0648\u0646 1 \u0639\u0644\u0649 \u0627\u0644\u0623\u0642\u0644.");
            }
            string trimmed = selectSql.Trim().TrimEnd(';');
            return trimmed + " LIMIT " + limit.ToString(CultureInfo.InvariantCulture);
        }

        public string BoolLiteral(bool value)
        {
            return value ? "TRUE" : "FALSE";
        }

        public string QuoteIdentifier(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("\u0627\u0633\u0645 \u0627\u0644\u062c\u062f\u0648\u0644 \u0623\u0648 \u0627\u0644\u0639\u0645\u0648\u062f \u0645\u0637\u0644\u0648\u0628.");
            }
            return "\"" + name.Replace("\"", "\"\"") + "\"";
        }

        public string ParameterPlaceholder(int index)
        {
            if (index < 0)
            {
                throw new ArgumentException("\u0631\u0642\u0645 \u0627\u0644\u0645\u0639\u0637\u0649 \u064a\u062c\u0628 \u0623\u0646 \u064a\u0643\u0648\u0646 \u0635\u0641\u0631\u064b\u0627 \u0623\u0648 \u0623\u0643\u0628\u0631.");
            }
            return "@p" + index.ToString(CultureInfo.InvariantCulture);
        }
    }
}
