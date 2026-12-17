using System;
using System.Collections.Generic;
using System.Text;

namespace HR.DAL
{
    /// <summary>
    /// Connection settings for one of the three supported engines.
    /// The password is held only as a DPAPI-protected Base64 cipher
    /// (see ProtectedConfig); it is decrypted solely inside
    /// BuildConnectionString and never appears in ToString or logs.
    /// </summary>
    public class DatabaseConfiguration
    {
        private static readonly string[] AllowedSslModes = new string[]
        {
            "Disable", "Allow", "Prefer", "Require", "VerifyCA", "VerifyFull"
        };

        public DatabaseConfiguration()
        {
            Engine = DatabaseEngine.Access;
            Port = 0;
            TimeoutSeconds = 0;
        }

        public DatabaseEngine Engine { get; set; }
        public string MdbPath { get; set; }
        public string Host { get; set; }
        public int Port { get; set; }
        public string DatabaseName { get; set; }
        public string Username { get; set; }

        /// <summary>DPAPI-protected password cipher (never plaintext on disk).</summary>
        public string EncryptedPassword { get; set; }

        public string SslMode { get; set; }
        public int TimeoutSeconds { get; set; }

        public bool IsPostgreSql
        {
            get
            {
                return Engine == DatabaseEngine.PostgreSqlLocal
                    || Engine == DatabaseEngine.PostgreSqlNetwork;
            }
        }

        /// <summary>Returns Arabic descriptions of every rule this configuration breaks.</summary>
        public List<string> Validate()
        {
            List<string> problems = new List<string>();
            if (Engine == DatabaseEngine.Access)
            {
                if (string.IsNullOrWhiteSpace(MdbPath))
                {
                    problems.Add("\u0645\u0633\u0627\u0631 \u0645\u0644\u0641 \u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a Access \u0645\u0637\u0644\u0648\u0628.");
                }
                return problems;
            }
            if (!IsPostgreSql)
            {
                problems.Add("\u0646\u0648\u0639 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u063a\u064a\u0631 \u0645\u0639\u0631\u0648\u0641.");
                return problems;
            }
            if (Engine == DatabaseEngine.PostgreSqlNetwork && string.IsNullOrWhiteSpace(Host))
            {
                problems.Add("\u0639\u0646\u0648\u0627\u0646 \u0627\u0644\u0633\u064a\u0631\u0641\u0631 (Host) \u0645\u0637\u0644\u0648\u0628 \u0641\u064a \u0648\u0636\u0639 PostgreSQL \u0627\u0644\u0634\u0628\u0643\u064a.");
            }
            if (string.IsNullOrWhiteSpace(DatabaseName))
            {
                problems.Add("\u0627\u0633\u0645 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u0645\u0637\u0644\u0648\u0628.");
            }
            if (string.IsNullOrWhiteSpace(Username))
            {
                problems.Add("\u0627\u0633\u0645 \u0627\u0644\u0645\u0633\u062a\u062e\u062f\u0645 \u0645\u0637\u0644\u0648\u0628.");
            }
            if (Port < 0 || Port > 65535)
            {
                problems.Add("\u0627\u0644\u0645\u0646\u0641\u0630 \u064a\u062c\u0628 \u0623\u0646 \u064a\u0643\u0648\u0646 \u0628\u064a\u0646 1 \u0648 65535 (\u0623\u0648 0 \u0644\u0627\u0633\u062a\u062e\u062f\u0627\u0645 \u0627\u0644\u0627\u0641\u062a\u0631\u0627\u0636\u064a 5432).");
            }
            if (TimeoutSeconds < 0)
            {
                problems.Add("\u0645\u0647\u0644\u0629 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u064a\u062c\u0628 \u0623\u0646 \u062a\u0643\u0648\u0646 \u062b\u0627\u0646\u064a\u0629 \u0648\u0627\u062d\u062f\u0629 \u0639\u0644\u0649 \u0627\u0644\u0623\u0642\u0644 (\u0623\u0648 0 \u0644\u0644\u0627\u0641\u062a\u0631\u0627\u0636\u064a).");
            }
            if (!string.IsNullOrWhiteSpace(SslMode) && !IsAllowedSslMode(SslMode))
            {
                problems.Add("\u0648\u0636\u0639 SSL \u063a\u064a\u0631 \u0645\u062f\u0639\u0648\u0645. \u0627\u0644\u0642\u064a\u0645 \u0627\u0644\u0645\u0633\u0645\u0648\u062d\u0629: Disable\u060c Allow\u060c Prefer\u060c Require\u060c VerifyCA\u060c VerifyFull.");
            }
            return problems;
        }

        /// <summary>
        /// SslMode actually used: explicit value when valid, "Prefer" for a
        /// network server and "Disable" for localhost otherwise.
        /// </summary>
        public string GetEffectiveSslMode()
        {
            if (!string.IsNullOrWhiteSpace(SslMode) && IsAllowedSslMode(SslMode))
            {
                return SslMode;
            }
            return Engine == DatabaseEngine.PostgreSqlNetwork ? "Prefer" : "Disable";
        }

        /// <summary>Host actually used: "localhost" when empty in local mode.</summary>
        public string GetEffectiveHost()
        {
            if (!string.IsNullOrWhiteSpace(Host))
            {
                return Host.Trim();
            }
            return "localhost";
        }

        /// <summary>
        /// Builds a ready-to-open connection string for the configured engine.
        /// Throws an Arabic InvalidOperationException when validation fails.
        /// </summary>
        public string BuildConnectionString()
        {
            List<string> problems = Validate();
            if (problems.Count > 0)
            {
                throw new InvalidOperationException(
                    "\u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u063a\u064a\u0631 \u0635\u0627\u0644\u062d\u0629: " + string.Join(" ", problems.ToArray()));
            }
            if (Engine == DatabaseEngine.Access)
            {
                return Db.BuildConnectionString(MdbPath);
            }
            StringBuilder builder = new StringBuilder();
            builder.Append("Host=").Append(GetEffectiveHost());
            if (Port > 0)
            {
                builder.Append(";Port=").Append(Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            builder.Append(";Database=").Append(DatabaseName.Trim());
            builder.Append(";Username=").Append(Username.Trim());
            builder.Append(";Password=").Append(ProtectedConfig.Unprotect(EncryptedPassword ?? string.Empty));
            if (TimeoutSeconds > 0)
            {
                builder.Append(";Timeout=").Append(TimeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            builder.Append(";SSL Mode=").Append(GetEffectiveSslMode());
            builder.Append(";Pooling=true");
            return builder.ToString();
        }

        /// <summary>Safe log/screen form: never contains the password.</summary>
        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("Engine=").Append(Engine);
            if (IsPostgreSql)
            {
                builder.Append(";Host=").Append(GetEffectiveHost());
                if (Port > 0)
                {
                    builder.Append(";Port=").Append(Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
                builder.Append(";Database=").Append(DatabaseName ?? string.Empty);
                builder.Append(";Username=").Append(Username ?? string.Empty);
                builder.Append(";SslMode=").Append(GetEffectiveSslMode());
            }
            else
            {
                builder.Append(";MdbPath=").Append(MdbPath ?? string.Empty);
            }
            builder.Append(";Password=***");
            return builder.ToString();
        }

        private static bool IsAllowedSslMode(string value)
        {
            for (int index = 0; index < AllowedSslModes.Length; index++)
            {
                if (string.Equals(AllowedSslModes[index], value.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
