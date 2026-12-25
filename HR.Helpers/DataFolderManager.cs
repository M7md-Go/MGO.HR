using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace HR.Helpers
{
    internal static class DataFolderManager
    {
        private static readonly string[] DataSubfolders = new string[]
        {
            "Database", "Logs", "Backups", "Photos", "Attachments", "Archive", "EmployeeFiles"
        };

        internal static void Ensure(string dataFolder, bool secureDefault)
        {
            try
            {
                EnsureRoot(dataFolder, secureDefault);
                foreach (string name in DataSubfolders)
                {
                    EnsureSubfolder(Path.Combine(dataFolder, name), name, secureDefault);
                }
            }
            catch (Exception error)
            {
                throw new InvalidOperationException(
                    "تعذر إنشاء مجلدات بيانات التطبيق في: " + dataFolder +
                    ". تأكد من صلاحية الكتابة ثم أعد المحاولة.", error);
            }
        }

        private static void EnsureRoot(string folder, bool secureDefault)
        {
            if (Directory.Exists(folder))
            {
                return;
            }
            Directory.CreateDirectory(folder);
            if (secureDefault)
            {
                SetRootSecurity(folder);
            }
        }

        private static void EnsureSubfolder(string folder, string name, bool secureDefault)
        {
            if (Directory.Exists(folder))
            {
                return;
            }
            Directory.CreateDirectory(folder);
            if (secureDefault)
            {
                SetSubfolderSecurity(folder, GetUserRights(name));
            }
        }

        private static FileSystemRights GetUserRights(string name)
        {
            if (name == "Database" || name == "Backups")
            {
                return FileSystemRights.Modify;
            }
            if (name == "Logs")
            {
                return FileSystemRights.ReadAndExecute | FileSystemRights.Write | FileSystemRights.AppendData;
            }
            return FileSystemRights.ReadAndExecute | FileSystemRights.Write;
        }

        private static void SetRootSecurity(string folder)
        {
            DirectorySecurity security = Directory.GetAccessControl(folder);
            security.SetAccessRuleProtection(true, false);
            AddFullControl(security, WellKnownSidType.BuiltinAdministratorsSid, true);
            AddFullControl(security, WellKnownSidType.LocalSystemSid, true);
            SecurityIdentifier users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
            security.AddAccessRule(new FileSystemAccessRule(users,
                FileSystemRights.ReadAndExecute | FileSystemRights.CreateDirectories,
                InheritanceFlags.None, PropagationFlags.None, AccessControlType.Allow));
            Directory.SetAccessControl(folder, security);
        }

        private static void SetSubfolderSecurity(string folder, FileSystemRights userRights)
        {
            DirectorySecurity security = Directory.GetAccessControl(folder);
            security.SetAccessRuleProtection(true, false);
            AddFullControl(security, WellKnownSidType.BuiltinAdministratorsSid, true);
            AddFullControl(security, WellKnownSidType.LocalSystemSid, true);
            SecurityIdentifier users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
            security.AddAccessRule(new FileSystemAccessRule(users, userRights,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None, AccessControlType.Allow));
            Directory.SetAccessControl(folder, security);
        }

        private static void AddFullControl(DirectorySecurity security, WellKnownSidType sidType, bool inherit)
        {
            SecurityIdentifier identifier = new SecurityIdentifier(sidType, null);
            InheritanceFlags inheritance = inherit
                ? InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit
                : InheritanceFlags.None;
            security.AddAccessRule(new FileSystemAccessRule(identifier, FileSystemRights.FullControl,
                inheritance, PropagationFlags.None, AccessControlType.Allow));
        }

        internal static void MigrateLegacyDatabase(string legacyPath, string currentPath)
        {
            if (string.Equals(Path.GetFullPath(legacyPath), Path.GetFullPath(currentPath),
                StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            if (!File.Exists(legacyPath) || File.Exists(currentPath))
            {
                return;
            }
            string temporaryPath = currentPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream source = new FileStream(legacyPath, FileMode.Open, FileAccess.Read, FileShare.None))
                using (FileStream target = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        target.Write(buffer, 0, read);
                    }
                }
                if (new FileInfo(temporaryPath).Length != new FileInfo(legacyPath).Length)
                {
                    throw new IOException("حجم النسخة المؤقتة لا يطابق ملف قاعدة البيانات الأصلي.");
                }
                if (File.Exists(currentPath))
                {
                    File.Delete(temporaryPath);
                    return;
                }
                File.Move(temporaryPath, currentPath);
            }
            catch (Exception error)
            {
                try
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
                catch (Exception)
                {
                }
                if (File.Exists(currentPath))
                {
                    return;
                }
                throw new InvalidOperationException(
                    "تعذر ترحيل قاعدة البيانات من: " + legacyPath + " إلى: " + currentPath +
                    ". لم يتم حذف الملف الأصلي. تأكد من صلاحية الكتابة والمساحة المتاحة.", error);
            }
        }
    }
}
