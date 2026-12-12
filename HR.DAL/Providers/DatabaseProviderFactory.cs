using System;
using System.Collections.Generic;

namespace HR.DAL
{
    /// <summary>
    /// Builds the engine provider for a saved configuration. This is the only
    /// place where a DatabaseEngine turns into a concrete provider, so engine
    /// switching is a configuration decision, never just a connection string.
    /// </summary>
    public static class DatabaseProviderFactory
    {
        public static IDatabaseProvider Create(DatabaseConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException("configuration");
            }
            switch (configuration.Engine)
            {
                case DatabaseEngine.Access:
                    return new AccessDatabaseProvider(configuration.MdbPath);
                case DatabaseEngine.PostgreSqlLocal:
                case DatabaseEngine.PostgreSqlNetwork:
                    return new PostgreSqlDatabaseProvider(configuration);
                default:
                    throw new InvalidOperationException(
                        "\u0646\u0648\u0639 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u063a\u064a\u0631 \u0645\u0639\u0631\u0648\u0641: " + configuration.Engine);
            }
        }

        /// <summary>Builds the provider for the saved setup, or throws when none exists (first run).</summary>
        public static IDatabaseProvider CreateFromSavedConfiguration()
        {
            DatabaseConfiguration configuration = DatabaseConfigurationStore.Load();
            if (configuration == null)
            {
                throw new InvalidOperationException(
                    "\u0644\u0627 \u064a\u0648\u062c\u062f \u0625\u0639\u062f\u0627\u062f \u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a \u0645\u062d\u0641\u0648\u0638 \u2014 \u064a\u062c\u0628 \u0639\u0631\u0636 \u0634\u0627\u0634\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f \u0623\u0648\u0644\u064b\u0627.");
            }
            return Create(configuration);
        }

        public static bool HasSavedConfiguration()
        {
            return DatabaseConfigurationStore.HasSavedConfiguration();
        }

        public static List<string> ValidateSaved()
        {
            DatabaseConfiguration configuration = DatabaseConfigurationStore.Load();
            if (configuration == null)
            {
                List<string> missing = new List<string>();
                missing.Add("\u0644\u0627 \u064a\u0648\u062c\u062f \u0625\u0639\u062f\u0627\u062f \u0645\u062d\u0641\u0648\u0638 \u2014 \u0627\u0633\u062a\u062e\u062f\u0645 \u0634\u0627\u0634\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f.");
                return missing;
            }
            return configuration.Validate();
        }
    }
}
