using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace HR.Helpers
{
    /// <summary>
    /// Application-wide context: current user, permissions, paths and machine info.
    /// Must be initialized at login (SetSession) before any BLL operation.
    /// </summary>
    public static class AppContext
    {
        private static HR.Entities.User _currentUser;
        private static HashSet<string> _permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Currently logged-in user, or null before login.</summary>
        public static HR.Entities.User CurrentUser
        {
            get { return _currentUser; }
        }

        /// <summary>True after a successful login.</summary>
        public static bool IsAuthenticated
        {
            get { return _currentUser != null; }
        }

        /// <summary>Machine name of the workstation running the application.</summary>
        public static string MachineName
        {
            get { return Environment.MachineName; }
        }

        /// <summary>Best-effort local IPv4 address; empty string when unavailable.</summary>
        public static string LocalIpAddress
        {
            get
            {
                try
                {
                    string hostName = Dns.GetHostName();
                    IPHostEntry entry = Dns.GetHostEntry(hostName);
                    foreach (IPAddress address in entry.AddressList)
                    {
                        if (address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            return address.ToString();
                        }
                    }
                }
                catch (Exception)
                {
                    // Network lookup failure is not fatal; caller receives an empty value.
                }
                return string.Empty;
            }
        }

        /// <summary>
        /// Absolute path of the read-only program folder (where the executable lives).
        /// Holds only program assets: executable, libraries, shipped schema SQL.
        /// </summary>
        public static string ProgramFolder
        {
            get
            {
                return AppDomain.CurrentDomain.BaseDirectory;
            }
        }

        /// <summary>Read-only program assets folder used for shipped schema and legacy files.</summary>
        public static string ContentFolder
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        /// <summary>
        /// Absolute path of the writable application data folder.
        /// Defaults to %ProgramData%\MGO.HR; DataFolder can override it with a
        /// rooted path or a path relative to ContentFolder.
        /// </summary>
        public static string DataFolder
        {
            get
            {
                string configured = System.Configuration.ConfigurationManager.AppSettings["DataFolder"];
                if (!string.IsNullOrWhiteSpace(configured))
                {
                    if (System.IO.Path.IsPathRooted(configured))
                    {
                        return configured;
                    }
                    return System.IO.Path.Combine(ContentFolder, configured);
                }
                return System.IO.Path.Combine(
                    System.Environment.GetFolderPath(System.Environment.SpecialFolder.CommonApplicationData),
                    "MGO.HR");
            }
        }

        /// <summary>
        /// True when legacy runtime files are present next to the executable;
        /// used to locate the old MDB during the non-destructive migration.
        /// </summary>
        private static bool HasLegacyDataInProgramFolder()
        {
            string baseDirectory = ProgramFolder;
            if (System.IO.Directory.Exists(System.IO.Path.Combine(baseDirectory, "Database")))
            {
                return true;
            }
            if (System.IO.Directory.Exists(System.IO.Path.Combine(baseDirectory, "Logs")))
            {
                return true;
            }
            if (System.IO.File.Exists(System.IO.Path.Combine(baseDirectory, "DatabaseSetup.xml")))
            {
                return true;
            }
            return System.IO.File.Exists(System.IO.Path.Combine(baseDirectory, "license.key"));
        }

        /// <summary>Full path of the main database file.</summary>
        public static string DatabasePath
        {
            get
            {
                string configured = System.Configuration.ConfigurationManager.AppSettings["DatabasePath"];
                if (!string.IsNullOrWhiteSpace(configured))
                {
                    if (System.IO.Path.IsPathRooted(configured))
                    {
                        return configured;
                    }
                    return System.IO.Path.Combine(ContentFolder, configured);
                }
                return System.IO.Path.Combine(DatabaseFolder, "ModernTime.mdb");
            }
        }

        /// <summary>Directory containing the Access database file.</summary>
        public static string DatabaseFolder
        {
            get { return System.IO.Path.Combine(DataFolder, "Database"); }
        }

        /// <summary>Full path of the schema DDL used only when creating a new database file.</summary>
        public static string SchemaPath
        {
            get
            {
                string configured = System.Configuration.ConfigurationManager.AppSettings["SchemaPath"];
                if (!string.IsNullOrWhiteSpace(configured))
                {
                    if (System.IO.Path.IsPathRooted(configured))
                    {
                        return configured;
                    }
                    return System.IO.Path.Combine(ContentFolder, configured);
                }
                string dataCandidate = System.IO.Path.Combine(DataFolder, "Database", "ModernTime_Schema.sql");
                if (System.IO.File.Exists(dataCandidate))
                {
                    return dataCandidate;
                }
                string programCandidate = System.IO.Path.Combine(ContentFolder, "Database", "ModernTime_Schema.sql");
                if (System.IO.File.Exists(programCandidate))
                {
                    return programCandidate;
                }
                return dataCandidate;
            }
        }

        /// <summary>Directory where log files are written.</summary>
        public static string LogsFolder
        {
            get { return System.IO.Path.Combine(DataFolder, "Logs"); }
        }

        public static string BackupsFolder
        {
            get { return System.IO.Path.Combine(DataFolder, "Backups"); }
        }

        public static string PhotosFolder
        {
            get { return System.IO.Path.Combine(DataFolder, "Photos"); }
        }

        public static string AttachmentsFolder
        {
            get { return System.IO.Path.Combine(DataFolder, "Attachments"); }
        }

        public static string ArchiveFolder
        {
            get { return System.IO.Path.Combine(DataFolder, "Archive"); }
        }

        public static string EmployeeFilesFolder
        {
            get { return System.IO.Path.Combine(DataFolder, "EmployeeFiles"); }
        }

        /// <summary>Creates the data folders and migrates a legacy MDB without deleting the original.</summary>
        public static void EnsureDataFolders()
        {
            bool secureDefault = string.IsNullOrWhiteSpace(
                System.Configuration.ConfigurationManager.AppSettings["DataFolder"]);
            DataFolderManager.Ensure(DataFolder, secureDefault);
            if (HasLegacyDataInProgramFolder() &&
                string.IsNullOrWhiteSpace(System.Configuration.ConfigurationManager.AppSettings["DatabasePath"]))
            {
                DataFolderManager.MigrateLegacyDatabase(
                    System.IO.Path.Combine(ContentFolder, "Database", "ModernTime.mdb"),
                    System.IO.Path.Combine(DatabaseFolder, "ModernTime.mdb"));
            }
        }

        /// <summary>Resolves an existing relative file from data first, then the program folder.</summary>
        public static string ResolveExistingFile(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }
            string candidate = relativePath.Trim();
            if (System.IO.Path.IsPathRooted(candidate))
            {
                return System.IO.File.Exists(candidate) ? candidate : null;
            }
            string current = System.IO.Path.Combine(DataFolder, candidate);
            if (System.IO.File.Exists(current))
            {
                return current;
            }
            string legacy = System.IO.Path.Combine(ContentFolder, candidate);
            return System.IO.File.Exists(legacy) ? legacy : null;
        }

        /// <summary>
        /// Registers an authenticated session. Called only by the Login BLL.
        /// </summary>
        public static void SetSession(HR.Entities.User user, bool isAdmin, IEnumerable<string> permissionKeys)
        {
            if (user == null)
            {
                throw new ArgumentNullException("user");
            }
            _currentUser = user;
            _permissions = new HashSet<string>(permissionKeys ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            IsCurrentUserAdmin = isAdmin;
        }

        /// <summary>Clears the session on logout.</summary>
        public static void ClearSession()
        {
            _currentUser = null;
            _permissions.Clear();
            IsCurrentUserAdmin = false;
        }

        /// <summary>True when the current user belongs to an administrator role.</summary>
        public static bool IsCurrentUserAdmin { get; private set; }

        /// <summary>
        /// Checks a required permission key (for example "Employees.Edit").
        /// Administrators always pass.
        /// </summary>
        public static bool HasPermission(string permissionKey)
        {
            if (!IsAuthenticated)
            {
                return false;
            }
            if (IsCurrentUserAdmin)
            {
                return true;
            }
            return _permissions.Contains(permissionKey);
        }

        /// <summary>
        /// Guards a BLL operation; throws UnauthorizedAccessException with an Arabic
        /// message when the current session lacks the required permission.
        /// </summary>
        public static void RequirePermission(string permissionKey)
        {
            if (!HasPermission(permissionKey))
            {
                throw new System.Security.SecurityException("ليس لديك الصلاحية لتنفيذ هذه العملية: " + permissionKey);
            }
        }

        /// <summary>
        /// True when the current session holds ANY of the given permission keys.
        /// Administrators always pass; an empty list denies (fail-safe).
        /// </summary>
        public static bool HasAnyPermission(string[] permissionKeys)
        {
            if (permissionKeys == null || permissionKeys.Length == 0)
            {
                return false;
            }
            if (IsCurrentUserAdmin)
            {
                return true;
            }
            for (int i = 0; i < permissionKeys.Length; i++)
            {
                if (_permissions.Contains(permissionKeys[i]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Guards a BLL operation that may be unlocked by several permission keys
        /// (fine-grained matrix: any one of them is sufficient).
        /// </summary>
        public static void RequireAnyPermission(string[] permissionKeys)
        {
            if (!HasAnyPermission(permissionKeys))
            {
                throw new System.Security.SecurityException("ليس لديك الصلاحية لتنفيذ هذه العملية.");
            }
        }
    }
}
