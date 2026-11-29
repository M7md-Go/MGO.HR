using System;
using System.Globalization;

namespace HR.DAL
{
    /// <summary>
    /// Microsoft Access (Jet OLEDB 4.0) SQL dialect. Mirrors the SQL the
    /// current DAL already emits: @@IDENTITY, SELECT TOP n, Now().
    /// </summary>
    public class AccessDialect : IDatabaseDialect
    {
        public string ProviderName
        {
            get { return "System.Data.OleDb"; }
        }

        public string NowFunction
        {
            get { return "Now()"; }
        }

        public string IdentitySelect()
        {
            return "SELECT @@IDENTITY";
        }

        public string ApplyLimit(string selectSql, int limit)
        {
            string trimmed = RequireSelect(selectSql);
            RequirePositiveLimit(limit);
            string topCount = limit.ToString(CultureInfo.InvariantCulture);
            if (trimmed.StartsWith("SELECT DISTINCT", StringComparison.OrdinalIgnoreCase))
            {
                return "SELECT DISTINCT TOP " + topCount + trimmed.Substring("SELECT DISTINCT".Length);
            }
            return "SELECT TOP " + topCount + trimmed.Substring("SELECT".Length);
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
            if (name.Contains("]"))
            {
                throw new ArgumentException("\u0627\u0633\u0645 \u0627\u0644\u062c\u062f\u0648\u0644 \u0623\u0648 \u0627\u0644\u0639\u0645\u0648\u062f \u0644\u0627 \u064a\u0645\u0643\u0646 \u0623\u0646 \u064a\u062d\u062a\u0648\u064a \u0639\u0644\u0649 \u0631\u0645\u0632 ']' \u0641\u064a Access.");
            }
            return "[" + name + "]";
        }

        public string ParameterPlaceholder(int index)
        {
            if (index < 0)
            {
                throw new ArgumentException("\u0631\u0642\u0645 \u0627\u0644\u0645\u0639\u0637\u0649 \u064a\u062c\u0628 \u0623\u0646 \u064a\u0643\u0648\u0646 \u0635\u0641\u0631\u064b\u0627 \u0623\u0648 \u0623\u0643\u0628\u0631.");
            }
            return "?";
        }

        private static string RequireSelect(string selectSql)
        {
            if (string.IsNullOrWhiteSpace(selectSql))
            {
                throw new ArgumentException("\u0627\u0633\u062a\u0639\u0644\u0627\u0645 SQL \u0645\u0637\u0644\u0648\u0628.");
            }
            return selectSql.Trim();
        }

        private static void RequirePositiveLimit(int limit)
        {
            if (limit < 1)
            {
                throw new ArgumentException("\u0639\u062f\u062f \u0627\u0644\u0635\u0641\u0648\u0641 \u0627\u0644\u0645\u0637\u0644\u0648\u0628 \u064a\u062c\u0628 \u0623\u0646 \u064a\u0643\u0648\u0646 1 \u0639\u0644\u0649 \u0627\u0644\u0623\u0642\u0644.");
            }
        }
    }
}
