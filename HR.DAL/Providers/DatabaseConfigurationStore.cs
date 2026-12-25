using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace HR.DAL
{
    /// <summary>
    /// Persists DatabaseConfiguration as XML next to the application data.
    /// The password field is already DPAPI-protected before it reaches this
    /// class, so the file on disk never contains a usable secret.
    /// </summary>
    public static class DatabaseConfigurationStore
    {
        private const string FileName = "DatabaseSetup.xml";

        public static string DefaultFilePath
        {
            get
            {
                string dataLegacyPath = Path.Combine(HR.Helpers.AppContext.DataFolder, FileName);
                if (File.Exists(dataLegacyPath))
                {
                    return dataLegacyPath;
                }
                return Path.Combine(HR.Helpers.AppContext.DataFolder, "Configuration", FileName);
            }
        }

        private static string GetLoadPath()
        {
            if (File.Exists(DefaultFilePath))
            {
                return DefaultFilePath;
            }
            string programLegacyPath = Path.Combine(HR.Helpers.AppContext.ProgramFolder, FileName);
            return File.Exists(programLegacyPath) ? programLegacyPath : DefaultFilePath;
        }

        public static bool HasSavedConfiguration()
        {
            return File.Exists(GetLoadPath());
        }

        public static void Save(DatabaseConfiguration configuration)
        {
            Save(configuration, DefaultFilePath);
        }

        public static void Save(DatabaseConfiguration configuration, string filePath)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException("configuration");
            }
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new InvalidOperationException("\u0645\u0633\u0627\u0631 \u0645\u0644\u0641 \u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u063a\u064a\u0631 \u0645\u062d\u062f\u062f.");
            }
            string folder = Path.GetDirectoryName(Path.GetFullPath(filePath));
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            XmlSerializer serializer = new XmlSerializer(typeof(DatabaseConfiguration));
            using (FileStream stream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                serializer.Serialize(stream, configuration);
            }
        }

        /// <summary>Loads the saved configuration, or null when none was saved yet.</summary>
        public static DatabaseConfiguration Load()
        {
            string loadPath = GetLoadPath();
            if (!File.Exists(loadPath))
            {
                return null;
            }
            return Load(loadPath);
        }

        public static DatabaseConfiguration Load(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return null;
            }
            XmlSerializer serializer = new XmlSerializer(typeof(DatabaseConfiguration));
            try
            {
                using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    return (DatabaseConfiguration)serializer.Deserialize(stream);
                }
            }
            catch (InvalidOperationException error)
            {
                throw new InvalidOperationException(
                    "\u0645\u0644\u0641 \u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u062a\u0627\u0644\u0641. \u0623\u0639\u062f \u0636\u0628\u0637 \u0627\u0644\u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0645\u0646 \u0634\u0627\u0634\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f.", error);
            }
            catch (XmlException error)
            {
                throw new InvalidOperationException(
                    "\u0645\u0644\u0641 \u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a \u062a\u0627\u0644\u0641. \u0623\u0639\u062f \u0636\u0628\u0637 \u0627\u0644\u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0645\u0646 \u0634\u0627\u0634\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f.", error);
            }
        }
    }
}
