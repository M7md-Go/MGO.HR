using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.UI.UI
{
    /// <summary>
    /// Commercial main shell: eight enterprise navigation groups (RTL, ENT3 blueprint 3.2)
    /// with secondary submenus instead of a side navigation,
    /// permission-filtered professional screens under each tab, open-window tab strip
    /// with per-tab close, MDI children always open maximized filling the parent,
    /// status bar, and background timers (auto backup / auto fingerprint download).
    /// Opens the Dashboard automatically at startup.
    /// 6.3 shell: brand + alerts quick access on the menu strip, unauthorized
    /// navigation entries hidden entirely (BLL enforcement unchanged), and a
    /// status bar showing engine / connection state / date and time.
    /// </summary>
    public class FrmMain : Form
    {
        public bool UserLoggedOut { get; private set; }

        private TabControl _tabs;
        private bool _syncingTabs;
        private Timer _backupTimer;
        private int? _lastAlertsCount;
        private FrmAlertToast _alertToast;
        private ToolStripStatusLabel _statusAlerts;
        private ToolStripStatusLabel _statusBackup;
        private ToolStripStatusLabel _statusConnection;
        private ToolStripStatusLabel _statusClock;
        private ToolStripLabel _menuAlerts;
        private Label _infoBarLabel;
        private ToolStripMenuItem _miEmployees;
        private ToolStripMenuItem _miSchedule;
        private ToolStripMenuItem _miAttendance;
        private ToolStripMenuItem _miLeaves;
        private ToolStripMenuItem _miTransactions;
        private ToolStripMenuItem _miAdmin;

        public FrmMain()
        {
            Theme.Apply(this, false); // MDI parent: Windows ignores mirrored layout here — explicit RTL containers used instead
            Text = Theme.AppTitle;
            Icon = Theme.AppIcon;
            IsMdiContainer = true;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1200, 720);
            Theme.ApplyMinimumSize(this);
            WindowState = FormWindowState.Maximized;

            FormClosing += OnFormClosingUserCheck;
            MdiChildActivate += delegate { SyncTabs(); };

            BuildStatusBar();
            BuildInfoBar();
            BuildTabs();
            BuildMenu();

            _backupTimer = new Timer();
            _backupTimer.Interval = 60000;
            _backupTimer.Tick += delegate
            {
                BackupBLL.RunAutoBackupIfDue();
                FingerprintBLL.RunAutoDownloadIfDue();
                RefreshAlertsCounter();
                RefreshInfoBar();
                RefreshClock();
                string blockReason = LicenseBLL.GetBlockReason();
                if (blockReason != null)
                {
                    // Signed licence: a running session must not outlive its validity.
                    Theme.ShowError(blockReason + "\nسيُغلق النظام الآن.");
                    Close();
                    return;
                }
            };
            _backupTimer.Start();
        }

        protected override void OnShown(EventArgs args)
        {
            base.OnShown(args);
            if (!CheckLicenseOnStartup())
            {
                return; // expired: CheckLicenseOnStartup already showed the error and asked the form to close
            }
            OpenModule("dashboard");
        }

        /// <summary>
        /// Signed licence check at startup: anything other than a valid licence → error + close
        /// (never opens the dashboard); 30 days or less remaining → a non-blocking warning.
        /// Returns false only when the form must close.
        /// </summary>
        private bool CheckLicenseOnStartup()
        {
            try
            {
                string blockReason = LicenseBLL.GetBlockReason();
                if (blockReason != null)
                {
                    Theme.ShowError(blockReason + "\nسيُغلق النظام الآن.");
                    Close();
                    return false;
                }
                LicenseState state = LicenseBLL.Evaluate();
                if (state.Status == LicenseStatus.Trial)
                {
                    // the trial warning fires on EVERY open, as long as the trial lasts
                    Theme.ShowInfo("نسخة تجريبية: متبقٍ " + state.DaysRemaining.Value + " يوم من أصل " + LicenseBLL.TrialDays + " يوم.\nعند انتهاء المدة سيُغلق النظام حتى إضافة ملف ترخيص license.key.");
                }
                else if (state.DaysRemaining != null && state.DaysRemaining.Value <= 30)
                {
                    string message = state.DaysRemaining.Value <= 0
                        ? "ينتهي ترخيص النظام اليوم."
                        : "تنبيه: ترخيص النظام ينتهي خلال " + state.DaysRemaining.Value + " يوم.";
                    Theme.ShowInfo(message + "\nيُرجى التواصل مع مطوّر النظام للتجديد.");
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMain.OnShown license check");
            }
            return true;
        }

        // ---------------- menu item model ----------------

        /// <summary>One menu entry under a top tab; Perms = any-of keys (empty/null = always visible).</summary>
        private class NavItem
        {
            public string Id;
            public string Label;
            public string[] Perms;

            public NavItem(string id, string label, string[] perms)
            {
                Id = id;
                Label = label;
                Perms = perms;
            }
        }

        private static bool AnyPermitted(string[] keys)
        {
            if (keys == null || keys.Length == 0)
            {
                return true;
            }
            foreach (string key in keys)
            {
                if (AppContext.HasPermission(key))
                {
                    return true;
                }
            }
            return false;
        }

        // ---------------- top menu tabs ----------------

        private void BuildMenu()
        {
            MenuStrip menu = new MenuStrip();
            menu.BackColor = Theme.ToolbarColor;
            menu.RightToLeft = RightToLeft.Yes; // RTL menu bar (top-level; mirrored layout is not applicable here)

            // ENT3 (blueprint 3.2 + approved NAVIGATION_MAP): eight functional groups with
            // secondary submenus; administrative functions separated from daily operations.
            // NavItem ids, permission keys and the F5/F6/F7 shortcuts are preserved verbatim.

            // Group 1: الرئيسية.
            ToolStripMenuItem miHome = new ToolStripMenuItem("الرئيسية");
            miHome.ShortcutKeys = Keys.Control | Keys.D1;
            miHome.DropDownItems.Add(StoreAndMenu(new NavItem("dashboard", "لوحة التحكم", null), Keys.F5));
            miHome.DropDownItems.Add(StoreAndMenu(new NavItem("alerts", "مركز التنبيهات", null), Keys.F7));
            miHome.DropDownItems.Add(StoreAndMenu(new NavItem("approvals", "مساحة الاعتماد (البنود المعلّقة)", null), Keys.F8)); // GAPS 7.2 item 2: approval workspace (perms enforced at each source BLL)

            // Group 2: شؤون العاملين.
            ToolStripMenuItem miEmployees = new ToolStripMenuItem("شؤون العاملين");
            miEmployees.ShortcutKeys = Keys.Control | Keys.D2;
            _miEmployees = miEmployees;
            miEmployees.DropDownItems.Add(StoreAndMenu(new NavItem("home-employees", "نظرة عامة", null), null)); // P3c module landing
            miEmployees.DropDownItems.Add(StoreAndMenu(new NavItem("employees", "إدارة الموظفين",
                new string[] { "Employees.View", "Employees.Add", "Employees.Edit", "Employees.Archive", "Employees.Delete" }), null));
            miEmployees.DropDownItems.Add(StoreAndMenu(new NavItem("emphistory", "سجل تاريخ الموظف",
                new string[] { "Employees.History", "Employees.Add", "Employees.Edit", "Employees.Archive", "Employees.Delete" }), null));
            miEmployees.DropDownItems.Add(new ToolStripSeparator());
            miEmployees.DropDownItems.Add(StoreAndMenu(new NavItem("archive", "أرشيف الموظفين",
                new string[] { "Archive.Execute" }), null));
            miEmployees.DropDownItems.Add(StoreAndMenu(new NavItem("org", "الهيكل التنظيمي",
                new string[] { "Org.Manage" }), null));

            // Group 3: الجداول والدوام.
            ToolStripMenuItem miSchedule = new ToolStripMenuItem("الجداول والدوام");
            miSchedule.ShortcutKeys = Keys.Control | Keys.D3;
            _miSchedule = miSchedule;
            miSchedule.DropDownItems.Add(StoreAndMenu(new NavItem("home-schedule", "نظرة عامة", null), null)); // P3c module landing
            miSchedule.DropDownItems.Add(StoreAndMenu(new NavItem("monthly", "الجدول الشهري (توزيع الورديات على الموظفين)",
                new string[] { "Schedule.Edit", "Schedule.Approve", "Schedule.Unlock" }), Keys.F6));
            miSchedule.DropDownItems.Add(StoreAndMenu(new NavItem("empschedule", "تعديل جدول موظف لأيام محددة",
                new string[] { "Schedule.Edit", "Schedule.Approve", "Schedule.Unlock" }), null));
            miSchedule.DropDownItems.Add(StoreAndMenu(new NavItem("schedchanges", "طلبات تعديل الورديات (بعد الاعتماد)",
                new string[] { "Schedule.Edit", "Schedule.Approve", "Schedule.Unlock" }), null));
            miSchedule.DropDownItems.Add(StoreAndMenu(new NavItem("monthlocks", "أقفال الأشهر",
                new string[] { "System.MonthLock", "Schedule.Approve" }), null));
            miSchedule.DropDownItems.Add(StoreGroup("الورديات والقوالب",
                StoreAndMenu(new NavItem("shifts", "الورديات", new string[] { "Org.Manage" }), null),
                StoreAndMenu(new NavItem("rottemplates", "قوالب أنظمة العمل الثابتة", new string[] { "Schedule.RotationManage" }), null)));

            // Group 4: الحضور والانصراف.
            ToolStripMenuItem miAttendance = new ToolStripMenuItem("الحضور والانصراف");
            miAttendance.ShortcutKeys = Keys.Control | Keys.D4;
            _miAttendance = miAttendance;
            miAttendance.DropDownItems.Add(StoreAndMenu(new NavItem("home-attendance", "نظرة عامة", null), null)); // P3c module landing
            miAttendance.DropDownItems.Add(StoreAndMenu(new NavItem("attengine", "محرك الحضور",
                new string[] { "Attendance.Engine", "Attendance.Edit" }), null));
            miAttendance.DropDownItems.Add(StoreAndMenu(new NavItem("adjustments", "تصحيحات الحضور اليدوية",
                new string[] { "Attendance.Edit", "Attendance.ApproveAdjust", "Reports.View" }), null));
            miAttendance.DropDownItems.Add(StoreAndMenu(new NavItem("attexceptions", "سجل استثناءات الحضور",
                new string[] { "Attendance.Edit", "Attendance.ApproveAdjust", "Reports.View" }), null));
            miAttendance.DropDownItems.Add(StoreAndMenu(new NavItem("holidays", "العطل الرسمية",
                new string[] { "Attendance.Holidays", "Attendance.Edit", "Attendance.ApproveAdjust", "Reports.View" }), null));
            miAttendance.DropDownItems.Add(StoreGroup("البصمات والأجهزة",
                StoreAndMenu(new NavItem("devices", "الأجهزة والبصمة",
                    new string[] { "Devices.Manage", "Fingerprint.Download", "Fingerprint.ReadUsers" }), null),
                StoreAndMenu(new NavItem("fplogs", "سجلات البصمات",
                    new string[] { "Devices.Manage", "Fingerprint.Download", "Fingerprint.ReadUsers" }), null),
                StoreAndMenu(new NavItem("fpimport", "استيراد بصمات من Excel",
                    new string[] { "Fingerprint.Import" }), null)));

            // Group 5: الإجازات.
            ToolStripMenuItem miLeaves = new ToolStripMenuItem("الإجازات");
            miLeaves.ShortcutKeys = Keys.Control | Keys.D5;
            _miLeaves = miLeaves;
            miLeaves.DropDownItems.Add(StoreAndMenu(new NavItem("home-leaves", "نظرة عامة", null), null)); // P3c module landing
            miLeaves.DropDownItems.Add(StoreAndMenu(new NavItem("leaves", "طلبات الإجازات",
                new string[] { "Leaves.Approve", "Leave.Create", "Leaves.Edit" }), null));
            miLeaves.DropDownItems.Add(StoreAndMenu(new NavItem("longleaves", "الإجازات طويلة المدة",
                new string[] { "Leaves.Approve", "Leave.Create" }), null));
            miLeaves.DropDownItems.Add(StoreAndMenu(new NavItem("leavepermissions", "الأذونات بالساعات",
                new string[] { "Leaves.Permissions", "Leaves.Approve" }), null));
            // Order aa2c7e45: fiscal-year batch balance entry by the authorized staff.
            miLeaves.DropDownItems.Add(StoreGroup("الأرصدة والسياسات",
                StoreAndMenu(new NavItem("leavebalances", "أرصدة الإجازات",
                    new string[] { "Leaves.Approve", "Leaves.Balances" }), null),
                StoreAndMenu(new NavItem("sickcycles", "الدورات المرضية (سجل الشرائح)",
                    new string[] { "Leaves.Approve", "Leaves.Balances" }), null),
                StoreAndMenu(new NavItem("balanceentry", "إدخال أرصدة الموظفين (فردي أو جماعي)",
                    new string[] { "Leaves.Approve", "Leaves.Balances" }), null),
                StoreAndMenu(new NavItem("parttime", "العمل بعض الوقت", new string[] { "Leaves.PartTime" }), null),
                StoreAndMenu(new NavItem("leavepolicies", "سياسات الإجازات", new string[] { "Leaves.Policy" }), null),
                StoreAndMenu(new NavItem("fiscalyears", "السنوات المالية",
                    new string[] { "Leaves.Approve", "Leaves.Balances" }), null),
                StoreAndMenu(new NavItem("carryforward", "إدارة الترحيل", new string[] { "Leaves.Adjust" }), null)));
            miLeaves.DropDownItems.Add(StoreGroup("التعريفات",
                StoreAndMenu(new NavItem("leavetypes", "أنواع الإجازات", new string[] { "Org.Manage" }), null),
                StoreAndMenu(new NavItem("longleavetypes", "أنواع الإجازات الطويلة", new string[] { "Org.Manage" }), null)));

            // Group 6: المعاملات الإدارية (missions/penalties from الإجازات, overtime from الحضور).
            ToolStripMenuItem miTransactions = new ToolStripMenuItem("المعاملات الإدارية");
            miTransactions.ShortcutKeys = Keys.Control | Keys.D6;
            _miTransactions = miTransactions;
            miTransactions.DropDownItems.Add(StoreAndMenu(new NavItem("home-transactions", "نظرة عامة", null), null)); // P3c module landing
            miTransactions.DropDownItems.Add(StoreAndMenu(new NavItem("missions", "المأموريات",
                new string[] { "Missions.Approve", "Mission.Create" }), null));
            miTransactions.DropDownItems.Add(StoreAndMenu(new NavItem("penalties", "الجزاءات",
                new string[] { "Penalties.Add" }), null));
            miTransactions.DropDownItems.Add(StoreAndMenu(new NavItem("overtime", "العمل الإضافي",
                new string[] { "Attendance.Overtime", "Overtime.Approve", "Attendance.Edit", "Reports.View" }), null));

            // Group 7: التقارير.
            ToolStripMenuItem miReports = new ToolStripMenuItem("التقارير");
            miReports.ShortcutKeys = Keys.Control | Keys.D7;
            miReports.DropDownItems.Add(StoreAndMenu(new NavItem("reports", "مركز التقارير (المعاينة والطباعة والتصدير)",
                new string[] { "Reports.View" }), null));

            // Group 8: إدارة النظام (users/security + settings + technical maintenance + session + info).
            ToolStripMenuItem miAdmin = new ToolStripMenuItem("إدارة النظام");
            miAdmin.ShortcutKeys = Keys.Control | Keys.D8;
            _miAdmin = miAdmin;
            miAdmin.DropDownItems.Add(StoreAndMenu(new NavItem("home-admin", "نظرة عامة", null), null)); // P3c module landing
            miAdmin.DropDownItems.Add(StoreGroup("المستخدمون والأمان",
                StoreAndMenu(new NavItem("users", "المستخدمون والصلاحيات", new string[] { "Users.Manage" }), null),
                StoreAndMenu(new NavItem("roles", "إدارة الأدوار",
                    new string[] { "Users.Manage", "Roles.Manage" }), null),
                StoreAndMenu(new NavItem("logins", "سجل الدخول", new string[] { "Audit.View" }), null),
                StoreAndMenu(new NavItem("audit", "سجل العمليات", new string[] { "Audit.View" }), null)));
            miAdmin.DropDownItems.Add(StoreGroup("الإعدادات",
                StoreAndMenu(new NavItem("settings", "الإعدادات", new string[] { "Settings.Manage" }), null),
                StoreAndMenu(new NavItem("printsettings", "إعدادات الطباعة والشعارات",
                    new string[] { "Settings.Manage", "Print.Manage" }), null)));
            miAdmin.DropDownItems.Add(StoreGroup("الصيانة التقنية",
                StoreAndMenu(new NavItem("backup", "النسخ الاحتياطي والاستعادة",
                    new string[] { "Backup.Execute", "Backup.Restore" }), null),
                StoreAndMenu(new NavItem("dbinfo", "معلومات ومراقبة قاعدة البيانات",
                    new string[] { "Settings.Manage", "Database.Manage" }), null),
                StoreAndMenu(new NavItem("dbtables", "استعراض الجداول",
                    new string[] { "Settings.Manage", "Database.Manage" }), null),
                StoreAndMenu(new NavItem("dbcleanup", "تنظيف السجلات القديمة",
                    new string[] { "Settings.Manage", "Database.Cleanup" }), null),
                StoreAndMenu(new NavItem("demo", "توليد بيانات تجريبية", new string[] { "Settings.Manage" }), null),
                DialogItem("نوع قاعدة البيانات وإعدادات الاتصال", "dbsettings", OnDatabaseSettingsClick),
                DialogItem("نقل البيانات من Access إلى PostgreSQL", "datatransfer", OnDataTransferClick),
                DialogItem("الترخيص والتفعيل", "license", delegate { OpenModule("license"); })));
            miAdmin.DropDownItems.Add(StoreGroup("الجلسة",
                DialogItem("تغيير كلمة المرور", "changepassword", OnChangePasswordClick),
                DialogItem("تسجيل الخروج", "logout", OnLogoutClick),
                DialogItem("إنهاء البرنامج", "exit", delegate { Close(); })));
            miAdmin.DropDownItems.Add(StoreGroup("معلومات",
                DialogItem("عن النظام", "about", OnAboutClick),
                DialogItem("المطوّر", "developer", OnDeveloperClick)));

            menu.Items.Add(miHome);
            menu.Items.Add(miEmployees);
            menu.Items.Add(miSchedule);
            menu.Items.Add(miAttendance);
            menu.Items.Add(miLeaves);
            menu.Items.Add(miTransactions);
            menu.Items.Add(miReports);
            menu.Items.Add(miAdmin);

            // 6.3 top bar: alerts quick access and the brand block (name + logo) at
            // the opposite end of the RTL strip; the alerts label mirrors the
            // status-bar counter and opens the alerts centre on click.
            ToolStripLabel alertsLabel = new ToolStripLabel("تنبيهات: 0");
            alertsLabel.ForeColor = Theme.StatusWarn;
            alertsLabel.Font = Theme.BodyFont();
            alertsLabel.ToolTipText = "فتح مركز التنبيهات";
            alertsLabel.Click += delegate { OpenModule("alerts"); };
            _menuAlerts = alertsLabel;
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(alertsLabel);

            menu.Items.Add(new ToolStripSeparator());
            ToolStripLabel brand = new ToolStripLabel(Theme.AppTitle);
            if (Theme.AppIcon != null)
            {
                brand.Image = Theme.AppIcon.ToBitmap();
                brand.ImageScaling = ToolStripItemImageScaling.SizeToFit;
            }
            brand.ForeColor = Theme.StatusInfo;
            brand.Font = Theme.TitleFont();
            menu.Items.Add(brand);

            HideUnauthorizedAndEmpty(menu.Items);
            MainMenuStrip = menu;
            Controls.Add(menu);
        }

        /// <summary>Secondary dropdown grouping related functions (approved ENT2b design:
        /// submenus inside each top-level group).</summary>
        private ToolStripMenuItem StoreGroup(string title, params ToolStripMenuItem[] items)
        {
            ToolStripMenuItem group = new ToolStripMenuItem(title);
            group.RightToLeft = RightToLeft.Yes;
            foreach (ToolStripMenuItem item in items)
            {
                group.DropDownItems.Add(item);
            }
            return group;
        }

        /// <summary>Direct-handler menu entry (dialog or session action) with its icon;
        // the handler itself performs any permission gate.</summary>
        private ToolStripMenuItem DialogItem(string label, string iconId, EventHandler onClick)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(label);
            item.Image = MenuIcons.For(iconId);
            item.Click += onClick;
            return item;
        }
        /// <summary>Permission-gated menu entry that opens a module by id.</summary>
        private ToolStripMenuItem StoreAndMenu(NavItem item, Keys? shortcut)
        {
            ToolStripMenuItem menu = new ToolStripMenuItem(item.Label);
            menu.Image = MenuIcons.For(item.Id);
            menu.Tag = item; // the module landing pages walk this tree (P3c) - permission state stays single-source
            if (shortcut.HasValue)
            {
                menu.ShortcutKeys = shortcut.Value;
            }
            if (AnyPermitted(item.Perms))
            {
                menu.Click += delegate { OpenModule(item.Id); };
            }
            else
            {
                menu.Enabled = false;
                menu.Available = false; // 6.3: an unauthorized entry is not displayed at all
            }
            return menu;
        }

        /// <summary>6.3: StoreAndMenu builds unauthorized entries disabled; this pass
        /// additionally hides every group/subgroup left without one visible entry and
        /// clears its shortcut so a hidden group can never open an empty menu, then
        /// hides separators left dangling by the hiding (first/last/adjacent-to-nothing).
        /// Leaf entries (NavItem or direct dialog handlers) are never touched here.
        /// Permission enforcement stays in the BLL - presentation only.</summary>
        private static void HideUnauthorizedAndEmpty(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                ToolStripMenuItem menu = item as ToolStripMenuItem;
                if (menu != null)
                {
                    HideUnauthorizedAndEmpty(menu.DropDownItems);
                }
            }
            foreach (ToolStripItem item in items)
            {
                ToolStripMenuItem menu = item as ToolStripMenuItem;
                if (menu == null || menu.DropDownItems.Count == 0)
                {
                    continue;
                }
                bool hasVisibleChild = false;
                foreach (ToolStripItem child in menu.DropDownItems)
                {
                    if (child.Available)
                    {
                        hasVisibleChild = true;
                        break;
                    }
                }
                if (!hasVisibleChild)
                {
                    menu.Available = false;
                    menu.ShortcutKeys = Keys.None;
                }
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (!(items[i] is ToolStripSeparator))
                {
                    continue;
                }
                bool before = false;
                for (int j = i - 1; j >= 0; j--)
                {
                    if (!(items[j] is ToolStripSeparator) && items[j].Available)
                    {
                        before = true;
                        break;
                    }
                }
                bool after = false;
                for (int j = i + 1; j < items.Count; j++)
                {
                    if (!(items[j] is ToolStripSeparator) && items[j].Available)
                    {
                        after = true;
                        break;
                    }
                }
                if (!before || !after)
                {
                    items[i].Available = false;
                }
            }
        }

        /// <summary>P3c: walks a menu subtree and returns the
        /// permission-visible navigation entries (module id + label) for
        /// the module landing pages — the single source of truth stays the
        /// menu tree itself; landing links never outlive it.</summary>
        internal void CollectNavLinks(ToolStripItemCollection items, List<KeyValuePair<string, string>> links)
        {
            foreach (ToolStripItem item in items)
            {
                ToolStripMenuItem menu = item as ToolStripMenuItem;
                if (menu == null)
                {
                    continue;
                }
                NavItem nav = menu.Tag as NavItem;
                if (nav != null)
                {
                    if (menu.Enabled && !nav.Id.StartsWith("home-", StringComparison.Ordinal))
                    {
                        links.Add(new KeyValuePair<string, string>(nav.Id, nav.Label));
                    }
                    continue;
                }
                CollectNavLinks(menu.DropDownItems, links);
            }
        }

        // ---------------- company / session info bar (ENT3, blueprint 3.1) ----------------

        /// <summary>Builds the approved info strip below the menu: company, branch scope,
        /// active fiscal year and the signed-in user. Read-only labels through BLL only;
        /// any data failure degrades to a dash instead of breaking startup.</summary>
        private void BuildInfoBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 26;
            bar.BackColor = Theme.ToolbarColor;
            bar.RightToLeft = RightToLeft.Yes;

            _infoBarLabel = new Label();
            _infoBarLabel.Dock = DockStyle.Fill;
            _infoBarLabel.TextAlign = ContentAlignment.MiddleLeft; // RTL.Yes mirrors this to the right edge
            _infoBarLabel.ForeColor = Theme.BodyTextColor;
            _infoBarLabel.Font = Theme.Font(9f);
            _infoBarLabel.Padding = new Padding(10, 0, 10, 0);
            bar.Controls.Add(_infoBarLabel);

            Controls.Add(bar);
            RefreshInfoBar();
        }

        /// <summary>Refreshes the info strip (company / branch / fiscal year / user) and the
        /// last-auto-backup status label in the status bar. Never throws.</summary>
        private void RefreshInfoBar()
        {
            if (_infoBarLabel == null || IsDisposed)
            {
                return;
            }
            try
            {
                string company = "-";
                List<Company> companies = OrganizationBLL.Companies(true);
                if (companies != null && companies.Count > 0)
                {
                    Company first = companies[0];
                    company = first.CompanyNameAr ?? first.CompanyNameEn ?? first.CompanyCode ?? "-";
                }
                string branchText = "-";
                List<Branch> branches = OrganizationBLL.Branches(true);
                if (branches != null && branches.Count == 1)
                {
                    branchText = branches[0].BranchName;
                }
                else if (branches != null && branches.Count > 1)
                {
                    branchText = branches.Count.ToString() + " فروع";
                }
                string fiscal = "-";
                try
                {
                    int balanceYear = LeaveBLL.BalanceYearFor(DateTime.Today);
                    fiscal = balanceYear.ToString() + " / " + LeaveBLL.FiscalEnd(balanceYear).Year.ToString();
                }
                catch (Exception unexpected)
                {
                    Logger.LogError(unexpected, "FrmMain.RefreshInfoBar.Fiscal");
                }
                string user = AppContext.CurrentUser != null
                    ? (AppContext.CurrentUser.FullName ?? AppContext.CurrentUser.Username)
                    : "";
                if (AppContext.IsCurrentUserAdmin)
                {
                    user = user + " (مسؤول النظام)";
                }
                else
                {
                    try
                    {
                        string roleName = UserBLL.CurrentRoleDisplayName();
                        if (!string.IsNullOrEmpty(roleName))
                        {
                            user = user + " (" + roleName + ")";
                        }
                    }
                    catch (Exception roleError)
                    {
                        Logger.LogError(roleError, "FrmMain.RefreshInfoBar.Role");
                    }
                }
                _infoBarLabel.Text = "الشركة: " + company
                    + "    |    الفرع: " + branchText
                    + "    |    السنة المالية: " + fiscal
                    + "    |    المستخدم: " + user;
                UpdateConnectionStatus(true);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMain.RefreshInfoBar");
                UpdateConnectionStatus(false);
            }
            RefreshBackupStatus();
        }

        /// <summary>Last automatic backup, shown read-only in the status bar. Never throws.</summary>
        private void RefreshBackupStatus()
        {
            if (_statusBackup == null || IsDisposed)
            {
                return;
            }
            try
            {
                List<BackupLog> log = BackupBLL.GetLog(1);
                if (log != null && log.Count > 0 && log[0].CreatedAt.HasValue)
                {
                    _statusBackup.Text = "آخر نسخة: " + log[0].CreatedAt.Value.ToString("yyyy-MM-dd HH:mm")
                        + (string.Equals(log[0].Status, "Completed", StringComparison.OrdinalIgnoreCase) ? "" : " (فشل)");
                    _statusBackup.ForeColor = string.Equals(log[0].Status, "Completed", StringComparison.OrdinalIgnoreCase)
                        ? SystemColors.ControlText : Theme.StatusBad;
                }
                else
                {
                    _statusBackup.Text = "آخر نسخة: -";
                    _statusBackup.ForeColor = SystemColors.ControlText;
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMain.RefreshBackupStatus");
            }
        }

        /// <summary>Date/time shown in the status bar; refreshed on the 60-second
        /// timer tick (minute display precision matches the tick, no extra timer).</summary>
        private void RefreshClock()
        {
            if (_statusClock == null || IsDisposed)
            {
                return;
            }
            _statusClock.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        }

        /// <summary>Connection state derived from the periodic info-bar refresh:
        /// the cycle queries the database through the BLL, so its outcome IS the
        /// last known connection result. Never throws.</summary>
        private void UpdateConnectionStatus(bool connected)
        {
            if (_statusConnection == null || IsDisposed)
            {
                return;
            }
            _statusConnection.Text = connected ? "الاتصال: متصل" : "الاتصال: منقطع";
            _statusConnection.ForeColor = connected ? SystemColors.ControlText : Theme.StatusBad;
        }

        /// <summary>Ctrl+W closes the active MDI child exactly like its tab close box;
        /// Ctrl+1..8 open the eight navigation groups (ShortcutKeys on the menu items).</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.W) && ActiveMdiChild != null)
            {
                ActiveMdiChild.Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ---------------- open-window tab strip ----------------

        private void BuildTabs()
        {
            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Top;
            _tabs.Height = 30;
            _tabs.Visible = false;
            _tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            _tabs.SizeMode = TabSizeMode.Normal;
            _tabs.ItemSize = new Size(190, 28);
            _tabs.Padding = new Point(6, 3);
            _tabs.DrawItem += TabsDrawItem;
            _tabs.MouseClick += TabsMouseClick;
            _tabs.SelectedIndexChanged += delegate
            {
                if (_syncingTabs || _tabs.SelectedTab == null)
                {
                    return;
                }
                Form child = _tabs.SelectedTab.Tag as Form;
                if (child != null && !child.IsDisposed && child != ActiveMdiChild)
                {
                    child.Activate();
                }
            };
            Controls.Add(_tabs);
        }

        private void SyncTabs()
        {
            _syncingTabs = true;
            try
            {
                for (int i = _tabs.TabPages.Count - 1; i >= 0; i--)
                {
                    Form existing = _tabs.TabPages[i].Tag as Form;
                    if (existing == null || existing.IsDisposed || Array.IndexOf(MdiChildren, existing) < 0)
                    {
                        _tabs.TabPages.RemoveAt(i);
                    }
                }
                Form active = ActiveMdiChild;
                int selectedIndex = -1;
                foreach (Form child in MdiChildren)
                {
                    TabPage page = null;
                    foreach (TabPage candidate in _tabs.TabPages)
                    {
                        if (object.ReferenceEquals(candidate.Tag, child))
                        {
                            page = candidate;
                            break;
                        }
                    }
                    if (page == null)
                    {
                        page = new TabPage();
                        page.Tag = child;
                        page.Text = child.Text;
                        _tabs.TabPages.Add(page);
                    }
                    else if (!string.Equals(page.Text, child.Text, StringComparison.Ordinal))
                    {
                        page.Text = child.Text;
                    }
                    if (child == active)
                    {
                        selectedIndex = _tabs.TabPages.IndexOf(page);
                    }
                }
                if (_tabs.TabPages.Count == 0)
                {
                    _tabs.Visible = false;
                }
                else
                {
                    _tabs.Visible = true;
                    if (selectedIndex >= 0 && _tabs.SelectedIndex != selectedIndex)
                    {
                        _tabs.SelectedIndex = selectedIndex;
                    }
                }
            }
            finally
            {
                _syncingTabs = false;
            }
        }

        private void TabsDrawItem(object sender, DrawItemEventArgs e)
        {
            Rectangle bounds = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush back = new SolidBrush(selected ? Theme.HeaderColor : Theme.ToolbarColor))
            {
                e.Graphics.FillRectangle(back, bounds);
            }
            Rectangle box = new Rectangle(bounds.Left + 5, bounds.Top + (bounds.Height - 13) / 2, 13, 13);
            using (Pen pen = new Pen(selected ? Color.White : Theme.NavOutlineColor, 1.5f))
            {
                e.Graphics.DrawLine(pen, box.Left + 3, box.Top + 3, box.Right - 3, box.Bottom - 3);
                e.Graphics.DrawLine(pen, box.Right - 3, box.Top + 3, box.Left + 3, box.Bottom - 3);
            }
            Rectangle textRect = new Rectangle(bounds.Left + 22, bounds.Top, bounds.Width - 26, bounds.Height);
            Color foreColor = selected ? Theme.HeaderTextColor : Theme.NavIdleText;
            using (SolidBrush fore = new SolidBrush(foreColor))
            {
                StringFormat format = new StringFormat();
                format.Alignment = StringAlignment.Far;
                format.LineAlignment = StringAlignment.Center;
                format.FormatFlags = StringFormatFlags.DirectionRightToLeft;
                format.Trimming = StringTrimming.EllipsisCharacter;
                e.Graphics.DrawString(_tabs.TabPages[e.Index].Text, Theme.Font(8.75f), fore, textRect, format);
            }
        }

        private void TabsMouseClick(object sender, MouseEventArgs e)
        {
            for (int i = 0; i < _tabs.TabPages.Count; i++)
            {
                Rectangle rect = _tabs.GetTabRect(i);
                Rectangle box = new Rectangle(rect.Left + 5, rect.Top + (rect.Height - 13) / 2, 13, 13);
                if (box.Contains(e.Location))
                {
                    Form child = _tabs.TabPages[i].Tag as Form;
                    if (child != null && !child.IsDisposed)
                    {
                        child.Close();
                    }
                    return;
                }
            }
        }

        // ---------------- module opening ----------------

        public void OpenModule(string id)
        {
            foreach (Form child in MdiChildren)
            {
                if (Equals(child.Tag, id))
                {
                    child.Activate();
                    return;
                }
            }
            Form form;
            switch (id)
            {
                case "dashboard": form = new FrmDashboard(this); break;
                case "alerts": form = new FrmAlerts(); break;
                case "approvals": form = new FrmApprovals(this); break;
                case "home-employees": form = new FrmModuleHome(this, _miEmployees); break;
                case "home-schedule": form = new FrmModuleHome(this, _miSchedule); break;
                case "home-attendance": form = new FrmModuleHome(this, _miAttendance); break;
                case "home-leaves": form = new FrmModuleHome(this, _miLeaves); break;
                case "home-transactions": form = new FrmModuleHome(this, _miTransactions); break;
                case "home-admin": form = new FrmModuleHome(this, _miAdmin); break;
                case "employees": form = new FrmEmployees(); break;
                case "org": form = new FrmLookupManager(); break;
                case "shifts": form = new FrmShifts(); break;
                case "monthly": form = new FrmMonthlySchedule(); break;
                case "attengine": form = new FrmAttendanceCalc(); break;
                case "devices": form = new FrmDevices(); break;
                case "fplogs": form = new FrmFingerprintLogs(); break;
                case "fpimport": form = new FrmFingerprintImport(); break;
                case "leaves": form = new FrmLeaves(); break;
                case "longleaves": form = new FrmLongLeaves(); break;
                case "missions": form = new FrmMissions(); break;
                case "penalties": form = new FrmPenalties(); break;
                case "reports": form = new FrmReports(); break;
                case "users": form = new FrmUsers(); break;
                case "audit": form = new FrmAuditLog(); break;
                case "monthlocks": form = new FrmMonthLocks(); break;
                case "license": form = new FrmLicense(); break;
                case "logins": form = new FrmLoginHistory(); break;
                case "backup": form = new FrmBackupRestore(); break;
                case "archive": form = new FrmArchive(); break;
                case "settings": form = new FrmSettings(); break;
                case "printsettings": form = new FrmPrintSettings(); break;
                case "leavetypes": form = new FrmLeaveTypes(); break;
                case "leavebalances": form = new FrmLeaveBalances(null); break;
                case "sickcycles": form = new FrmSickCycles(); break;
                case "balanceentry": form = new FrmBalanceEntry(); break;
                case "leavepermissions": form = new FrmLeavePermissions(); break;
                case "parttime": form = new FrmPartTime(); break;
                case "leavepolicies": form = new FrmLeavePolicies(); break;
                case "fiscalyears": form = new FrmFiscalYears(); break;
                case "carryforward": form = new FrmCarryForward(); break;
                case "empschedule": form = new FrmEmployeeSchedule(); break;
                case "schedchanges": form = new FrmScheduleChanges(); break;
                case "rottemplates": form = new FrmRotationTemplates(); break;
                case "longleavetypes": form = new FrmLongLeaveTypes(); break;
                case "holidays": form = new FrmPublicHolidays(); break;
                case "overtime": form = new FrmOvertime(); break;
                case "adjustments": form = new FrmAdjustments(); break;
                case "attexceptions": form = new FrmAttendanceExceptions(); break;
                case "emphistory": form = new FrmEmployeeHistory(); break;
                case "roles": form = new FrmRoles(); break;
                case "dbinfo": form = new FrmDbInfo(); break;
                case "dbtables": form = new FrmDbTables(); break;
                case "dbcleanup": form = new FrmDataCleanup(); break;
                case "demo": form = new FrmDemoData(); break;
                default: return;
            }
            form.Tag = id;
            ShowForm(form);
        }

        private void ShowForm(Form form)
        {
            foreach (Form child in MdiChildren)
            {
                // P3c: the six module landing pages share one Form type, so the
                // single-instance rule matches the module id (Tag) too; every
                // existing screen type has exactly one id, so nothing changes there.
                if (child.GetType() == form.GetType() && Equals(child.Tag, form.Tag))
                {
                    form.Dispose();
                    child.Activate();
                    return;
                }
            }
            form.MdiParent = this;
            form.WindowState = FormWindowState.Maximized; // every screen opens filling the parent window
            form.FormClosed += delegate { SyncTabs(); RefreshAlertsCounter(); };
            form.Show();
            SyncTabs();
        }

        private void OnDatabaseSettingsClick(object sender, EventArgs e)
        {
            if (!AppContext.HasAnyPermission(new string[] { "Database.Manage", "Settings.Manage" }))
            {
                Theme.ShowError("لا تملك صلاحية تغيير إعدادات قاعدة البيانات.");
                return;
            }
            using (FrmDatabaseSettings dialog = new FrmDatabaseSettings())
            {
                dialog.ShowDialog(this);
            }
        }

        private void OnDataTransferClick(object sender, EventArgs e)
        {
            if (!AppContext.HasAnyPermission(new string[] { "Database.Manage", "Settings.Manage" }))
            {
                Theme.ShowError("لا تملك صلاحية نقل البيانات بين محركات قواعد البيانات.");
                return;
            }
            using (FrmDataTransfer dialog = new FrmDataTransfer())
            {
                dialog.ShowDialog(this);
            }
        }

        // ---------------- about ----------------

        private void OnAboutClick(object sender, EventArgs args)
        {
            using (FrmAbout dialog = new FrmAbout())
            {
                dialog.ShowDialog(this);
            }
        }

        private void OnDeveloperClick(object sender, EventArgs args)
        {
            try
            {
                System.Diagnostics.Process.Start("https://github.com/M7md-Go/MGO.HR");
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMain.OnDeveloperClick");
                Theme.ShowError("لم يتم فتح الرابط. افتح المتصفح يدويًا: https://github.com/M7md-Go/MGO.HR");
            }
        }

        // ---------------- status bar ----------------

        /// <summary>Fixed-width gap between the status-bar fields (approved 7-a
        /// design: replaces the previous wide text spacers; visual only - the
        /// field set, its order and its identities are unchanged).</summary>
        private static ToolStripStatusLabel CreateStatusSpacer()
        {
            ToolStripStatusLabel spacer = new ToolStripStatusLabel();
            spacer.AutoSize = false;
            spacer.Width = Theme.Scale(24);
            return spacer;
        }

        private void BuildStatusBar()
        {
            StatusStrip status = new StatusStrip();
            // approved 7-a unification: same surface as the info bar and the
            // idle tabs so the three strips read as one visual band.
            status.BackColor = Theme.ToolbarColor;
            ToolStripStatusLabel statusUser = new ToolStripStatusLabel();
            ToolStripStatusLabel statusDate = new ToolStripStatusLabel();
            statusUser.Text = "المستخدم: " + (AppContext.CurrentUser != null ?
                (AppContext.CurrentUser.FullName ?? AppContext.CurrentUser.Username) : "") +
                (AppContext.IsCurrentUserAdmin ? " (مسؤول النظام)" : "");
            statusDate.Text = "الجهاز: " + AppContext.MachineName;

            _statusBackup = new ToolStripStatusLabel();
            _statusBackup.Text = "آخر نسخة: -";

            _statusAlerts = new ToolStripStatusLabel();
            _statusAlerts.Text = "تنبيهات: 0";
            _statusAlerts.ForeColor = Theme.StatusWarn;
            _statusAlerts.DoubleClickEnabled = true;
            _statusAlerts.Click += delegate { OpenModule("alerts"); };

            status.Items.Add(statusUser);
            status.Items.Add(CreateStatusSpacer());
            status.Items.Add(statusDate);
            status.Items.Add(CreateStatusSpacer());
            status.Items.Add(_statusBackup);
            status.Items.Add(CreateStatusSpacer());
            status.Items.Add(_statusAlerts);

            // 6.3 status bar: the active engine (read-only, fixed per session), the
            // connection state driven by the 60-second refresh cycle, and the clock.
            ToolStripStatusLabel statusEngine = new ToolStripStatusLabel();
            statusEngine.Text = "قاعدة البيانات: " + DatabaseBLL.ActiveEngineName();
            _statusConnection = new ToolStripStatusLabel();
            _statusConnection.Text = "الاتصال: -";
            _statusClock = new ToolStripStatusLabel();
            RefreshClock();
            status.Items.Add(CreateStatusSpacer());
            status.Items.Add(statusEngine);
            status.Items.Add(CreateStatusSpacer());
            status.Items.Add(_statusConnection);
            status.Items.Add(CreateStatusSpacer());
            status.Items.Add(_statusClock);

            Controls.Add(status);
            RefreshAlertsCounter();
        }

        /// <summary>Refreshes the alerts count in the status bar (never throws).</summary>
        private void RefreshAlertsCounter()
        {
            if (_statusAlerts == null || IsDisposed)
            {
                return;
            }
            try
            {
                int count = AlertsBLL.Summary().Count;
                _statusAlerts.Text = "تنبيهات: " + count;
                _statusAlerts.ForeColor = count > 0 ? Theme.StatusWarn : SystemColors.ControlText;
                if (_lastAlertsCount.HasValue && count > _lastAlertsCount.Value)
                {
                    ShowAlertToast(count);
                }
                if (_menuAlerts != null)
                {
                    _menuAlerts.Text = "تنبيهات: " + count;
                }
                _lastAlertsCount = count;
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMain.RefreshAlertsCounter");
            }
        }

        private void ShowAlertToast(int count)
        {
            if (_alertToast != null)
            {
                _alertToast.Close();
                _alertToast = null;
            }
            _alertToast = new FrmAlertToast(
                "لديك " + count + " تنبيه جديد بانتظار الإجراء — انقر لفتح مركز التنبيهات",
                delegate { OpenModule("alerts"); });
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            _alertToast.Location = new Point(area.Left + 12, area.Bottom - _alertToast.Height - 48);
            _alertToast.FormClosed += delegate { _alertToast = null; };
            _alertToast.Show(this);
        }

        // ---------------- lifecycle ----------------

        private void OnLogoutClick(object sender, EventArgs args)
        {
            if (!Theme.Confirm("هل تريد تسجيل الخروج؟"))
            {
                return;
            }
            UserBLL.Logout();
            UserLoggedOut = true;
            Close();
        }

        private void OnChangePasswordClick(object sender, EventArgs args)
        {
            try
            {
                ShowChangePassword();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMain.OnChangePasswordClick");
                Theme.ShowError("حدث خطأ غير متوقع. تم حفظ التفاصيل في السجلات.");
            }
        }

        private void ShowChangePassword()
        {
            using (FrmChangePassword dialog = new FrmChangePassword())
            {
                dialog.ShowDialog(this);
            }
        }

        private void OnFormClosingUserCheck(object sender, FormClosingEventArgs args)
        {
            if (UserLoggedOut)
            {
                return;
            }
            if (!Theme.Confirm("هل تريد إنهاء البرنامج؟"))
            {
                args.Cancel = true;
            }
            else
            {
                if (AppContext.IsAuthenticated)
                {
                    UserBLL.Logout();
                }
            }
        }
    }
}
