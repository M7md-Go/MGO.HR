using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml.Serialization;

namespace LicenseStudio
{
    /// <summary>One company the developer licenses. Each company holds its
    /// subscription history (issued licence records).</summary>
    public class CompanyRecord
    {
        public string Id;
        public string Name;
        public string Contact;
        public string Notes;
        public List<LicenceRecord> Licences = new List<LicenceRecord>();

        public LicenceRecord FindActive()
        {
            for (int i = 0; i < Licences.Count; i++)
            {
                if (Licences[i].Status == LicenceRecord.StatusActive)
                {
                    return Licences[i];
                }
            }
            return null;
        }
    }

    /// <summary>One issued (or renewed / revoked) licence of a company. Dates are
    /// persisted as yyyy-MM-dd strings so the XML store stays trivially
    /// portable; accessors parse them back.</summary>
    public class LicenceRecord
    {
        public const string StatusActive = "Active";
        public const string StatusSuperseded = "Superseded";
        public const string StatusRevoked = "Revoked";

        public string LicenseId;
        public string Licensee;
        public string PlanName;
        public string IssuedDate;    // yyyy-MM-dd or empty
        public string ExpiresDate;   // yyyy-MM-dd or empty = unlimited
        public string MachineCode;   // empty = any machine
        public string Notes;
        public string Status;
        public string CreatedAt;     // yyyy-MM-dd HH:mm (record creation)
        public string FileName;      // saved licence file name in the Licenses folder

        public DateTime? GetIssuedAt()
        {
            return LicenceFile.ParseDate(IssuedDate);
        }

        public DateTime? GetExpiresAt()
        {
            return LicenceFile.ParseDate(ExpiresDate);
        }

        public bool IsActive()
        {
            return Status == StatusActive;
        }

        public string StatusText()
        {
            if (Status == StatusActive)
            {
                return "\u0646\u0634\u0637";
            }
            if (Status == StatusRevoked)
            {
                return "\u0645\u0644\u063a\u0649";
            }
            return "\u0645\u0633\u062a\u0628\u062f\u0644";
        }
    }

    /// <summary>
    /// The studio's local persistence: one XML file next to the executable
    /// holding every company and its licence history, plus the remembered
    /// private-key path. The private key ITSELF is never stored here - only
    /// the path on the developer's machine. Issued licence files are kept in
    /// a "Licenses" sub-folder, one file per issue/renewal.
    /// </summary>
    public class CompanyStore
    {
        public string PrivateKeyPath = "";
        public List<CompanyRecord> Companies = new List<CompanyRecord>();

        public static string DefaultFilePath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LicenseStudio.xml");
        }

        /// <summary>The default private-key location NEXT TO THE EXECUTABLE -
        /// the studio discovers it automatically on startup so the developer
        /// never opens a file dialog (drop license-private.xml beside
        /// LicenseStudio.exe and everything just works).</summary>
        public static string DefaultPrivateKeyPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "license-private.xml");
        }

        /// <summary>Pure-ish: creates the store XML file on first run so the
        /// tool starts with ZERO manual setup; an existing file is never
        /// touched.</summary>
        public static void EnsureStoreFile(string path)
        {
            if (File.Exists(path))
            {
                return;
            }
            Save(new CompanyStore(), path);
        }

        /// <summary>Pure: automatic private-key discovery - the remembered path
        /// when it exists, else the default license-private.xml beside the
        /// executable, else null (caller decides whether to fall back to a
        /// dialog).</summary>
        public static string ResolvePrivateKeyPath(string rememberedPath)
        {
            if (!string.IsNullOrEmpty(rememberedPath) && File.Exists(rememberedPath))
            {
                return rememberedPath;
            }
            string defaultPath = DefaultPrivateKeyPath();
            if (File.Exists(defaultPath))
            {
                return defaultPath;
            }
            return null;
        }

        public static string LicensesFolder()
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Licenses");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            return folder;
        }

        public static CompanyStore Load(string path)
        {
            if (!File.Exists(path))
            {
                return new CompanyStore();
            }
            XmlSerializer serializer = new XmlSerializer(typeof(CompanyStore));
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read))
            {
                CompanyStore store = (CompanyStore)serializer.Deserialize(stream);
                if (store.Companies == null)
                {
                    store.Companies = new List<CompanyRecord>();
                }
                return store;
            }
        }

        public static void Save(CompanyStore store, string path)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(CompanyStore));
            using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                serializer.Serialize(stream, store);
            }
        }

        /// <summary>Pure: marks every ACTIVE licence of the company as superseded except
        /// the given licence id (kept active) - the company then has exactly one
        /// active licence after each issue/renewal.</summary>
        public static int SupersedeActiveLicences(CompanyRecord company, string keepLicenseId)
        {
            int changed = 0;
            for (int i = 0; i < company.Licences.Count; i++)
            {
                LicenceRecord record = company.Licences[i];
                if (record.IsActive() && record.LicenseId != keepLicenseId)
                {
                    record.Status = LicenceRecord.StatusSuperseded;
                    changed++;
                }
            }
            return changed;
        }

        /// <summary>Pure: a unique-enough licence id MT-yyyyMMddHHmmss-fff.</summary>
        public static string NewLicenseId()
        {
            return "MT-" + DateTime.Now.ToString("yyyyMMddHHmmssfff");
        }

        /// <summary>Pure: Windows-safe file name for the issued licence file.</summary>
        public static string SafeFileName(string companyName, string licenseId)
        {
            string name = companyName ?? "";
            StringBuilder builder = new StringBuilder();
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool bad = false;
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (invalid[j] == c)
                    {
                        bad = true;
                        break;
                    }
                }
                if (!bad)
                {
                    builder.Append(c);
                }
            }
            string safe = builder.ToString().Trim();
            if (safe.Length == 0)
            {
                safe = "company";
            }
            return safe + "-" + licenseId + ".key";
        }
    }
}
