using System;
using HR.Helpers;

namespace HR.DAL
{
    /// <summary>Failure categories for database connection attempts.</summary>
    public enum DatabaseFailureCategory
    {
        Unknown,
        DriverMissing,
        ServerNotInstalledOrStopped,
        Unreachable,
        AuthenticationFailed,
        DatabaseMissing,
        IncompatibleVersion
    }

    /// <summary>
    /// Maps raw database exceptions to a user-facing Arabic category.
    /// Matching uses type names and message/SQLSTATE markers, so it works
    /// without a compile-time Npgsql reference. Passwords never appear in
    /// provider exception messages, and any logged configuration is masked
    /// (DatabaseConfiguration.ToString()).
    /// </summary>
    public static class ConnectionFailureClassifier
    {
        public static DatabaseFailureCategory Classify(Exception error)
        {
            for (Exception current = error; current != null; current = current.InnerException)
            {
                DatabaseFailureCategory category = ClassifySingle(current);
                if (category != DatabaseFailureCategory.Unknown)
                {
                    return category;
                }
            }
            return DatabaseFailureCategory.Unknown;
        }

        /// <summary>Logs the original error and wraps it with the Arabic category message.</summary>
        public static InvalidOperationException Explain(Exception error, DatabaseConfiguration configuration)
        {
            Logger.LogError(error, "Database connection");
            DatabaseFailureCategory category = Classify(error);
            string details = configuration == null ? string.Empty : "\n" + configuration.ToString();
            return new InvalidOperationException(ArabicMessage(category) + details, error);
        }

        public static string ArabicMessage(DatabaseFailureCategory category)
        {
            switch (category)
            {
                case DatabaseFailureCategory.ServerNotInstalledOrStopped:
                    return "\u0644\u0627 \u064a\u0648\u062c\u062f \u062e\u062f\u0645\u0629 PostgreSQL \u0645\u0633\u062a\u062c\u064a\u0628\u0629 \u0639\u0644\u0649 \u0647\u0630\u0627 \u0627\u0644\u0639\u0646\u0648\u0627\u0646 \u0648\u0627\u0644\u0645\u0646\u0641\u0630 "
                        + "(\u0627\u0644\u0633\u064a\u0631\u0641\u0631 \u063a\u064a\u0631 \u0645\u062b\u0628\u0651\u062a \u0623\u0648 \u0627\u0644\u062e\u062f\u0645\u0629 \u0645\u0648\u0642\u0641\u0629).";
                case DatabaseFailureCategory.Unreachable:
                    return "\u062a\u0639\u0630\u0651\u0631 \u0627\u0644\u0648\u0635\u0648\u0644 \u0625\u0644\u0649 \u0627\u0644\u0633\u064a\u0631\u0641\u0631 \u2014 \u062a\u062d\u0642\u0642 \u0645\u0646 \u0627\u0644\u0634\u0628\u0643\u0629/VPN \u0648\u0645\u0646 \u0635\u062d\u0629 \u0627\u0644\u0639\u0646\u0648\u0627\u0646 \u0648\u0627\u0644\u0645\u0646\u0641\u0630.";
                case DatabaseFailureCategory.AuthenticationFailed:
                    return "\u0641\u0634\u0644\u062a \u0627\u0644\u0645\u0635\u0627\u062f\u0642\u0629 \u2014 \u0627\u0633\u0645 \u0627\u0644\u0645\u0633\u062a\u062e\u062f\u0645 \u0623\u0648 \u0643\u0644\u0645\u0629 \u0627\u0644\u0645\u0631\u0648\u0631 \u063a\u064a\u0631 \u0635\u062d\u064a\u062d.";
                case DatabaseFailureCategory.DatabaseMissing:
                    return "\u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u0627\u0644\u0645\u0637\u0644\u0648\u0628\u0629 \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f\u0629 \u0639\u0644\u0649 \u0627\u0644\u0633\u064a\u0631\u0641\u0631 \u2014 \u0627\u0633\u062a\u062e\u062f\u0645 \u062e\u064a\u0627\u0631 \u0625\u0646\u0634\u0627\u0621 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a.";
                case DatabaseFailureCategory.IncompatibleVersion:
                    return "\u0625\u0635\u062f\u0627\u0631 \u0645\u0643\u062a\u0628\u0629 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0623\u0648 \u0627\u0644\u0633\u064a\u0631\u0641\u0631 \u063a\u064a\u0631 \u0645\u062a\u0648\u0627\u0641\u0642 (\u0645\u062b\u0644\u064b\u0627 Npgsql \u0642\u062f\u064a\u0645 \u0644\u0627 \u064a\u062f\u0639\u0645 SCRAM-SHA-256).";
                case DatabaseFailureCategory.DriverMissing:
                    return "\u0645\u0643\u062a\u0628\u0629 Npgsql.dll \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f\u0629 \u0628\u062c\u0627\u0646\u0628 \u0627\u0644\u0628\u0631\u0646\u0627\u0645\u062c \u2014 \u0623\u0639\u062f \u062a\u062b\u0628\u064a\u062a \u0627\u0644\u062d\u0632\u0645\u0629.";
                default:
                    return "\u062e\u0637\u0623 \u063a\u064a\u0631 \u0645\u062a\u0648\u0642\u0639 \u0623\u062b\u0646\u0627\u0621 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0628\u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a.";
            }
        }

        private static DatabaseFailureCategory ClassifySingle(Exception error)
        {
            string typeName = error.GetType().Name;
            string message = error.Message ?? string.Empty;
            if (typeName == "SocketException" || typeName == "HttpListenerException")
            {
                return DatabaseFailureCategory.Unreachable;
            }
            if (message.Contains("28P01")
                || message.IndexOf("password authentication failed", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DatabaseFailureCategory.AuthenticationFailed;
            }
            if (message.Contains("3D000")
                || (message.IndexOf("does not exist", StringComparison.OrdinalIgnoreCase) >= 0
                    && message.IndexOf("database", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return DatabaseFailureCategory.DatabaseMissing;
            }
            if (message.Contains("08001") || message.Contains("08006")
                || message.IndexOf("Connection refused", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DatabaseFailureCategory.ServerNotInstalledOrStopped;
            }
            if (message.IndexOf("No such host", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DatabaseFailureCategory.Unreachable;
            }
            if (message.IndexOf("Authentication method", StringComparison.OrdinalIgnoreCase) >= 0
                || (message.IndexOf("unsupported", StringComparison.OrdinalIgnoreCase) >= 0
                    && message.IndexOf("protocol", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return DatabaseFailureCategory.IncompatibleVersion;
            }
            return DatabaseFailureCategory.Unknown;
        }
    }
}
