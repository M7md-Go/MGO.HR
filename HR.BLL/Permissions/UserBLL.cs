using System;
using System.Collections.Generic;
using HR.DAL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.BLL
{
    /// <summary>
    /// Authentication and user management (Phase 1 W4 / rule 21, decision D6):
    /// SHA-256 + salt, failed-attempt lockout from AppSettings, effective
    /// permissions Default-Deny (BR-19) loaded into AppContext at login.
    /// </summary>
    public static class UserBLL
    {
        private const string DefaultAdminUsername = "admin";
        private const string DefaultAdminPassword = "Admin@123";

        /// <summary>Login flow: verification, lockout, permission load, session, audit.</summary>
        public static User Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                throw new BusinessException("يرجى إدخال اسم المستخدم وكلمة المرور.");
            }
            int maxAttempts = SettingsBLL.GetInt("Sec.MaxFailedLogins", 5);
            username = username.Trim();

            User user = UserDAL.GetByUsername(username);
            if (user == null)
            {
                RecordLogin(null, false);
                throw new BusinessException("اسم المستخدم أو كلمة المرور غير صحيحة.");
            }
            if (user.IsDisabled == true)
            {
                RecordLogin(user.UserId, false);
                throw new BusinessException("الحساب موقوف. تواصل مع مسؤول النظام.");
            }
            if (user.IsLocked == true)
            {
                RecordLogin(user.UserId, false);
                throw new BusinessException("الحساب مقفل بسبب محاولات دخول فاشلة. يرجى التواصل مع مسؤول النظام لإعادة التفعيل.");
            }
            if (!PasswordHasher.Verify(password, user.Salt, user.PwdHash))
            {
                int failedLogins = (user.FailedLogins ?? 0) + 1;
                UserDAL.RecordFailedLogin(user.UserId, failedLogins, maxAttempts);
                RecordLogin(user.UserId, false);
                if (failedLogins >= maxAttempts)
                {
                    throw new BusinessException("تم قفل الحساب بعد " + failedLogins + " محاولات فاشلة. تواصل مع مسؤول النظام.");
                }
                throw new BusinessException("اسم المستخدم أو كلمة المرور غير صحيحة. المحاولات المتبقية: " + (maxAttempts - failedLogins));
            }

            // Signed licence: without a valid licence covering this machine
            // nobody can log in (renewal is a new developer-signed licence file).
            LicenseBLL.EnsureLoginAllowed();

            UserDAL.RecordSuccessfulLogin(user.UserId);
            RecordLogin(user.UserId, true);

            // S-02 gradual upgrade: legacy SHA-256 (v1) hashes are re-hashed
            // with PBKDF2 right after a successful login — same password, new
            // salt-preserving format, no forced reset, no audit noise (this
            // is a hash-format migration, not a password change).
            if (PasswordHasher.IsLegacyHash(user.PwdHash))
            {
                string upgradedHash = PasswordHasher.Hash(password, user.Salt);
                UserDAL.ChangePassword(user.UserId, upgradedHash, user.Salt);
                user.PwdHash = upgradedHash;
                Logger.LogInfo("UserBLL.Login", "PBKDF2 hash upgrade for user=" + username);
            }

            // S-01: forced password change — either the stored flag is set
            // (bootstrap admin / admin reset) or the login password still is
            // the known bootstrap default (covers databases upgraded before
            // the MustChangePassword column existed). No default password may
            // reach the application shell.
            bool mustChange = user.MustChangePassword == true ||
                PasswordHasher.Verify(DefaultAdminPassword, user.Salt, user.PwdHash);
            user.MustChangePassword = mustChange;
            if (mustChange)
            {
                Logger.LogInfo("UserBLL.Login", "forced password change for user=" + username);
            }

            bool isAdmin = false;
            if (user.RoleId != null)
            {
                Role role = UserDAL.GetRole(user.RoleId.Value);
                isAdmin = role != null && role.IsAdmin == true;
            }
            List<string> permissions = GetEffectivePermissions(user);
            AppContext.SetSession(user, isAdmin, permissions);
            Logger.LogInfo("UserBLL.Login", "user=" + username);
            return user;
        }

        /// <summary>Logs out the current session with an audit entry.</summary>
        public static void Logout()
        {
            if (AppContext.IsAuthenticated)
            {
                AuditBLL.Log("Users.Logout", "Users", AppContext.CurrentUser.UserId.ToString(), null, null);
            }
            AppContext.ClearSession();
        }

        /// <summary>Effective permissions: role grants adjusted by user overrides (BR-19 Default-Deny).</summary>
        public static List<string> GetEffectivePermissions(User user)
        {
            List<string> effective = new List<string>();
            if (user == null || user.RoleId == null)
            {
                return effective;
            }
            List<string> roleKeys = UserDAL.GetRolePermissionKeys(user.RoleId.Value);
            Dictionary<string, bool> overrides = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, bool> pair in UserDAL.GetUserOverrides(user.UserId))
            {
                overrides[pair.Key] = pair.Value;
            }
            foreach (string roleKey in roleKeys)
            {
                if (!overrides.ContainsKey(roleKey))
                {
                    effective.Add(roleKey);
                }
            }
            foreach (KeyValuePair<string, bool> pair in overrides)
            {
                if (!effective.Contains(pair.Key))
                {
                    effective.Add(pair.Key);
                }
            }
            return effective;
        }

        // ---------------- first admin bootstrap ----------------

        /// <summary>
        /// Creates the initial admin account only when the Users table is empty.
        /// Initial credentials: admin / Admin@123 — must be changed at first login.
        /// </summary>
        public static bool InitializeFirstAdmin()
        {
            if (UserDAL.CountUsers() > 0)
            {
                return false;
            }
            Role adminRole = UserDAL.GetRoleByRoleName("Admin");
            if (adminRole == null)
            {
                throw new BusinessException("لم يتم العثور على دور Admin في قاعدة البيانات.");
            }
            string salt = PasswordHasher.NewSalt();
            User admin = new User();
            admin.Username = DefaultAdminUsername;
            admin.PwdHash = PasswordHasher.Hash(DefaultAdminPassword, salt);
            admin.Salt = salt;
            admin.FullName = "مسؤول النظام";
            admin.RoleId = adminRole.RoleId;
            admin.IsDisabled = false;
            admin.IsLocked = false;
            admin.MustChangePassword = true;
            admin.CreatedAt = DateTime.Now;
            int userId = UserDAL.Insert(admin);
            Logger.LogInfo("UserBLL.InitializeFirstAdmin", "bootstrap admin created id=" + userId);
            return true;
        }

        // ---------------- user management ----------------

        /// <summary>Creates a user account (permission "Users.Manage").</summary>
        public static int CreateUser(string username, string fullName, int roleId, string password, int? deptId)
        {
            AppContext.RequirePermission("Users.Manage");
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new BusinessException("اسم المستخدم إلزامي.");
            }
            username = username.Trim();
            if (UserDAL.UsernameExists(username, null))
            {
                throw new BusinessException("اسم المستخدم '" + username + "' مستخدم بالفعل.");
            }
            ValidatePassword(password);
            string salt = PasswordHasher.NewSalt();
            User user = new User();
            user.Username = username;
            user.PwdHash = PasswordHasher.Hash(password, salt);
            user.Salt = salt;
            user.FullName = fullName;
            user.RoleId = roleId;
            user.DeptId = deptId;
            user.IsDisabled = false;
            user.IsLocked = false;
            user.CreatedBy = AppContext.CurrentUser != null ? (int?)AppContext.CurrentUser.UserId : null;
            int newId = UserDAL.Insert(user);
            AuditBLL.Log("Users.Add", "Users", newId.ToString(), null, username);
            return newId;
        }

        /// <summary>Changes the password of the current session user (or another user by admins).</summary>
        public static void ChangePassword(int userId, string currentPassword, string newPassword)
        {
            if (!AppContext.IsAuthenticated)
            {
                throw new BusinessException("الجلسة غير مسجلة الدخول.");
            }
            if (AppContext.CurrentUser.UserId != userId && AppContext.HasPermission("Users.Manage") == false)
            {
                throw new BusinessException("لا يمكنك تغيير كلمة مرور مستخدم آخر.");
            }
            User user = UserDAL.GetById(userId);
            if (user == null)
            {
                throw new BusinessException("المستخدم غير موجود.");
            }
            if (!PasswordHasher.Verify(currentPassword, user.Salt, user.PwdHash))
            {
                throw new BusinessException("كلمة المرور الحالية غير صحيحة.");
            }
            ValidatePassword(newPassword);
            string salt = PasswordHasher.NewSalt();
            UserDAL.ChangePassword(userId, PasswordHasher.Hash(newPassword, salt), salt);
            User afterChange = UserDAL.GetById(userId);
            afterChange.PwdHash = null;
            afterChange.Salt = null;
            AuditBLL.Log("Users.ChangePassword", "Users", userId.ToString(), null, afterChange.Username);
        }

        /// <summary>Re-enables a locked account (permission "Users.Manage").</summary>
        public static void Unlock(int userId)
        {
            AppContext.RequirePermission("Users.Manage");
            UserDAL.UnlockUser(userId);
            AuditBLL.Log("Users.Unlock", "Users", userId.ToString(), "Locked", "Unlocked");
        }

        public static void SetDisabled(int userId, bool disabled)
        {
            AppContext.RequirePermission("Users.Manage");
            if (AppContext.CurrentUser != null && AppContext.CurrentUser.UserId == userId && disabled)
            {
                throw new BusinessException("لا يمكنك إيقاف حسابك الحالي.");
            }
            if (disabled)
            {
                User target = UserDAL.GetById(userId);
                if (target != null && target.RoleId != null)
                {
                    Role targetRole = UserDAL.GetRole(target.RoleId.Value);
                    if (targetRole != null && targetRole.IsAdmin == true && UserDAL.CountActiveAdmins() <= 1)
                    {
                        throw new BusinessException("لا يمكن إيقاف آخر مسؤول نشط في النظام.");
                    }
                }
            }
            UserDAL.SetDisabled(userId, disabled);
            AuditBLL.Log("Users.SetDisabled", "Users", userId.ToString(), null, disabled ? "Disabled" : "Enabled");
        }

        // ---------------- Phase 10: browse + profile + security ----------------

        /// <summary>User list for the management screen (never any hash) — permission "Users.Manage".</summary>
        public static List<UserView> ListUsers()
        {
            AppContext.RequirePermission("Users.Manage");
            return UserDAL.ListUsers();
        }

        /// <summary>UserId-to-display-name map (FullName, falling back to Username)
        /// for grids that show who approved/edited/recorded a row. Intentionally
        /// ungated: it exposes colleague display names only - no roles, no
        /// permissions, no login data - the same data the audit log already shows
        /// to Audit.View users.</summary>
        public static Dictionary<int, string> GetUserDisplayNames()
        {
            Dictionary<int, string> map = new Dictionary<int, string>();
            foreach (UserView user in UserDAL.ListUsers())
            {
                map[user.UserId] = string.IsNullOrWhiteSpace(user.FullName) ? user.Username : user.FullName;
            }
            return map;
        }

        /// <summary>Raw permission keys granted to a role (permission "Users.Manage").</summary>
        public static List<string> GetRoleKeys(int roleId)
        {
            AppContext.RequireAnyPermission(new string[] { "Users.Manage", "Roles.Manage" });
            return UserDAL.GetRolePermissionKeys(roleId);
        }

        /// <summary>Per-user overrides for the matrix screen (permission "Users.Manage").</summary>
        public static List<KeyValuePair<string, bool>> GetUserOverrides(int userId)
        {
            AppContext.RequirePermission("Users.Manage");
            return UserDAL.GetUserOverrides(userId);
        }

        /// <summary>Permission catalog for the matrix screen — permission "Users.Manage".</summary>
        public static List<Permission> GetPermissionsCatalog()
        {
            AppContext.RequirePermission("Users.Manage");
            return UserDAL.GetAllPermissions();
        }

        /// <summary>Recent login attempts — permission "Audit.View" (security trail).</summary>
        public static List<LoginHistory> GetLoginHistory(int? userId, int maxRows)
        {
            AppContext.RequirePermission("Audit.View");
            return UserDAL.SearchLoginHistory(userId, maxRows);
        }

        /// <summary>Role list for combos — permission "Users.Manage".</summary>
        public static List<Role> GetRoles()
        {
            AppContext.RequireAnyPermission(new string[] { "Users.Manage", "Roles.Manage" });
            return UserDAL.GetAllRoles();
        }

        /// <summary>Display name of the signed-in user's own role for the main shell
        /// info bar (6.3): a self-read of the session user's role only - no other
        /// role data is exposed, so no permission gate applies (users always see
        /// their own role). Returns null when there is no session or role.</summary>
        public static string CurrentRoleDisplayName()
        {
            if (AppContext.CurrentUser == null || AppContext.CurrentUser.RoleId == null)
            {
                return null;
            }
            Role role = UserDAL.GetRole(AppContext.CurrentUser.RoleId.Value);
            return role != null ? role.RoleName : null;
        }

        /// <summary>Creates a non-admin role (unique Arabic-validated name, audit "Roles.Create").</summary>
        public static int CreateRole(string roleName)
        {
            AppContext.RequireAnyPermission(new string[] { "Users.Manage", "Roles.Manage" });
            roleName = (roleName ?? "").Trim();
            ValidateRoleName(roleName);
            if (UserDAL.GetRoleByRoleName(roleName) != null)
            {
                throw new BusinessException("اسم الدور '" + roleName + "' مستخدم بالفعل.");
            }
            int roleId = UserDAL.InsertRole(roleName);
            AuditBLL.Log("Roles.Create", "Roles", roleId.ToString(), null, roleName);
            return roleId;
        }

        /// <summary>Renames a role; the built-in admin role may not be renamed (audit "Roles.Rename").</summary>
        public static void RenameRole(int roleId, string roleName)
        {
            AppContext.RequireAnyPermission(new string[] { "Users.Manage", "Roles.Manage" });
            Role stored = UserDAL.GetRole(roleId);
            if (stored == null)
            {
                throw new BusinessException("الدور المطلوب تعديله غير موجود.");
            }
            if (stored.IsAdmin == true)
            {
                throw new BusinessException("دور مشرف النظام مدمج ولا يمكن إعادة تسميته.");
            }
            roleName = (roleName ?? "").Trim();
            ValidateRoleName(roleName);
            Role duplicate = UserDAL.GetRoleByRoleName(roleName);
            if (duplicate != null && duplicate.RoleId != roleId)
            {
                throw new BusinessException("اسم الدور '" + roleName + "' مستخدم بالفعل.");
            }
            string oldName = stored.RoleName;
            UserDAL.UpdateRoleName(roleId, roleName);
            AuditBLL.Log("Roles.Rename", "Roles", roleId.ToString(), oldName, roleName);
        }

        /// <summary>
        /// Deletes a role after two guards: admin roles are built-in and role
        /// assignment blocks deletion (no orphaned users — audit "Roles.Delete").
        /// </summary>
        public static void DeleteRole(int roleId)
        {
            AppContext.RequireAnyPermission(new string[] { "Users.Manage", "Roles.Manage" });
            Role stored = UserDAL.GetRole(roleId);
            if (stored == null)
            {
                throw new BusinessException("الدور المطلوب حذفه غير موجود.");
            }
            if (stored.IsAdmin == true)
            {
                throw new BusinessException("دور مشرف النظام مدمج ولا يمكن حذفه.");
            }
            long users = UserDAL.CountUsersInRole(roleId);
            if (users > 0)
            {
                throw new BusinessException("لا يمكن حذف الدور لارتباطه بـ " + users +
                    " مستخدم — انقل المستخدمين إلى دور آخر أولًا.");
            }
            UserDAL.DeleteRole(roleId);
            AuditBLL.Log("Roles.Delete", "Roles", roleId.ToString(), stored.RoleName, null);
        }

        /// <summary>Accounts currently assigned to one role (roles screen column).</summary>
        public static long CountUsersInRole(int roleId)
        {
            AppContext.RequirePermission("Users.Manage");
            return UserDAL.CountUsersInRole(roleId);
        }

        /// <summary>Role name for display (drives both add and rename dialogs).</summary>
        private static void ValidateRoleName(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
            {
                throw new BusinessException("أدخل اسم الدور.");
            }
            if (roleName.Length > 50)
            {
                throw new BusinessException("اسم الدور لا يتجاوز 50 حرفًا.");
            }
        }

        /// <summary>
        /// Updates username / full name / role / department (rule 21 + BR-20):
        /// unique username, a user cannot change his own role, and the last
        /// active admin account cannot be demoted (audit "Users.Update").
        /// </summary>
        public static void UpdateUser(int userId, string username, string fullName, int roleId, int? deptId)
        {
            AppContext.RequirePermission("Users.Manage");
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new BusinessException("اسم المستخدم إلزامي.");
            }
            username = username.Trim();
            if (UserDAL.UsernameExists(username, userId))
            {
                throw new BusinessException("اسم المستخدم '" + username + "' مستخدم بالفعل.");
            }
            User user = UserDAL.GetById(userId);
            if (user == null)
            {
                throw new BusinessException("المستخدم غير موجود.");
            }
            if (AppContext.CurrentUser != null && AppContext.CurrentUser.UserId == userId && user.RoleId != roleId)
            {
                throw new BusinessException("لا يمكن تغيير دور حسابك الحالي.");
            }
            if (user.RoleId != null && user.RoleId != roleId)
            {
                Role currentRole = UserDAL.GetRole(user.RoleId.Value);
                if (currentRole != null && currentRole.IsAdmin == true && UserDAL.CountActiveAdmins() <= 1)
                {
                    throw new BusinessException("لا يمكن تنزيل دور آخر مسؤول نشط في النظام.");
                }
            }
            UserDAL.UpdateProfile(userId, username, fullName, roleId, deptId);
            AuditBLL.Log("Users.Update", "Users", userId.ToString(), user.Username, username);
        }

        /// <summary>Admin password reset (permission "Users.Manage") — audit without any secret value.</summary>
        public static void ResetPassword(int userId, string newPassword)
        {
            AppContext.RequirePermission("Users.Manage");
            User user = UserDAL.GetById(userId);
            if (user == null)
            {
                throw new BusinessException("المستخدم غير موجود.");
            }
            ValidatePassword(newPassword);
            string salt = PasswordHasher.NewSalt();
            UserDAL.ChangePassword(userId, PasswordHasher.Hash(newPassword, salt), salt);
            // S-01: an admin-set password is temporary — the user must change
            // it at the next login (the admin never knows the final secret).
            UserDAL.SetMustChangePassword(userId, true);
            UserDAL.UnlockUser(userId);
            AuditBLL.Log("Users.ResetPassword", "Users", userId.ToString(), null, user.Username);
        }

        /// <summary>
        /// Grants / revokes a permission on a role (permission "Users.Manage").
        /// The Admin role is intentionally not editable: it is IsAdmin and has
        /// every permission by definition (rule 36 decision).
        /// </summary>
        public static void SetRolePermission(int roleId, int permissionId, bool granted)
        {
            AppContext.RequireAnyPermission(new string[] { "Users.Manage", "Roles.Manage" });
            Role role = UserDAL.GetRole(roleId);
            if (role == null)
            {
                throw new BusinessException("الدور غير موجود.");
            }
            if (role.IsAdmin == true)
            {
                throw new BusinessException("دور Admin يملك جميع الصلاحيات ولا يجوز تعديل مصفوفته.");
            }
            if (granted)
            {
                UserDAL.GrantToRole(roleId, permissionId);
                AuditBLL.Log("Permissions.Grant", "RolePermissions", roleId + ":" + permissionId, null, "Granted");
            }
            else
            {
                UserDAL.RevokeFromRole(roleId, permissionId);
                AuditBLL.Log("Permissions.Revoke", "RolePermissions", roleId + ":" + permissionId, "Granted", null);
            }
        }

        /// <summary>
        /// Sets (or clears with granted = null) a per-user override on top of
        /// the role matrix (permission "Users.Manage").
        /// </summary>
        public static void SetUserOverride(int userId, int permissionId, bool? granted)
        {
            AppContext.RequirePermission("Users.Manage");
            User user = UserDAL.GetById(userId);
            if (user == null)
            {
                throw new BusinessException("المستخدم غير موجود.");
            }
            if (user.RoleId != null)
            {
                Role role = UserDAL.GetRole(user.RoleId.Value);
                if (role != null && role.IsAdmin == true)
                {
                    throw new BusinessException("طالما الحساب بدور Admin فلا حاجة لتجاوزات صلاحيات.");
                }
            }
            UserDAL.SetUserOverride(userId, permissionId, granted);
            AuditBLL.Log("Permissions.UserOverride", "UserPermissions",
                userId + ":" + permissionId, null,
                granted == null ? "Default" : (granted.Value ? "Granted" : "Revoked"));
        }

        /// <summary>
        /// S-01: the known bootstrap default can never be (re)chosen as a
        /// password — first-login change must lead away from it permanently.
        /// </summary>
        private static bool IsDefaultPassword(string password)
        {
            return string.Equals(password, DefaultAdminPassword, StringComparison.Ordinal);
        }

        /// <summary>
        /// S-01 post-check for the forced-change dialog: fresh read of the
        /// current session user (self-check only — no permission needed) to
        /// confirm the flag was actually cleared by a successful change.
        /// </summary>
        public static bool MustStillChangePassword(int userId)
        {
            if (!AppContext.IsAuthenticated || AppContext.CurrentUser.UserId != userId)
            {
                throw new BusinessException("الجلسة غير مسجّلة الدخول.");
            }
            User fresh = UserDAL.GetById(userId);
            return fresh == null || fresh.MustChangePassword == true;
        }

        /// <summary>Password policy: at least 8 characters, letters and digits (rule 21).</summary>
        private static void ValidatePassword(string password)
        {
            if (IsDefaultPassword(password))
            {
                throw new BusinessException("لا يجوز استخدام كلمة المرور الافتراضية — اختر كلمة مرور جديدة خاصة بك.");
            }
            if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            {
                throw new BusinessException("كلمة المرور يجب أن تكون 8 أحرف على الأقل.");
            }
            bool hasLetter = false;
            bool hasDigit = false;
            foreach (char character in password)
            {
                if (char.IsLetter(character))
                {
                    hasLetter = true;
                }
                if (char.IsDigit(character))
                {
                    hasDigit = true;
                }
            }
            if (!hasLetter || !hasDigit)
            {
                throw new BusinessException("كلمة المرور يجب أن تحتوي على أحرف وأرقام معًا.");
            }
        }

        private static void RecordLogin(int? userId, bool success)
        {
            try
            {
                UserDAL.InsertLoginHistory(userId, success, AppContext.MachineName, AppContext.LocalIpAddress);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "UserBLL.RecordLogin failed");
            }
        }
    }
}
