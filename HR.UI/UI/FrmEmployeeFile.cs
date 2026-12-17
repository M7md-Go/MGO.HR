using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.UI.UI
{
    /// <summary>
    /// Employee file center (ENT4b, blueprint 5.2): a DISPLAY center for the
    /// eleven approved sections - it shows and directs, it never processes.
    /// Operations stay in their independent screens (edit, schedule, leaves...).
    /// Governing rules implemented here: employment history is never replaced
    /// by current values (sections 4/11 show the stored before/after record),
    /// permissions gate whole tabs as visible-but-disabled (the menu pattern),
    /// and every section loads in its own try/catch so one failing section
    /// never takes the whole file down. Data access is BLL-only.
    /// </summary>
    public class FrmEmployeeFile : Form
    {
        private readonly int _employeeId;
        private Employee _employee;
        private TabControl _tabs;
        private Label _lblTitle;
        private Label _lblStatusPill;
        private Button _btnEdit;
        private TabPage _tabHistory;
        private TabPage _tabAttendance;
        private TabPage _tabLeaves;
        private TabPage _tabMissions;
        private TabPage _tabPenalties;
        private TabPage _tabDocuments;
        private TabPage _tabChanges;
        private DataGridView _gridLifecycle;
        private DataGridView _gridChanges;
        private DataGridView _gridAttendance;
        private NumericUpDown _numAttYear;
        private ComboBox _cboAttMonth;
        private DataGridView _gridBalances;
        private DataGridView _gridLeaves;
        private DataGridView _gridMissions;
        private DataGridView _gridPermissions;
        private DataGridView _gridPenalties;
        private DataGridView _gridOvertime;
        private DataGridView _gridDocuments;
        private Label _errHistory;
        private Label _errAttendance;
        private Label _errLeaves;
        private Label _errMissions;
        private Label _errPenalties;
        private Label _errDocuments;
        private Label _errChanges;
        private Label _lblEmptyLifecycle;
        private Label _lblEmptyChanges;
        private Label _lblEmptyAtt;
        private Label _lblAttCount;
        private Label _lblEmptyBalances;
        private Label _lblEmptyLeaves;
        private Label _lblEmptyMissions;
        private Label _lblEmptyPermissions;
        private Label _lblEmptyPenalties;
        private Label _lblEmptyOvertime;
        private Label _lblEmptyDocs;
        private List<EmployeeHistory> _historyRows;
        private Dictionary<int, string> _companyNames;
        private Dictionary<int, string> _branchNames;
        private Dictionary<int, string> _departmentNames;
        private Dictionary<int, string> _sectionNames;
        private Dictionary<int, string> _jobTitleNames;

        private static readonly string[] MonthNames = new string[]
        {
            "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
            "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"
        };

        public FrmEmployeeFile(int employeeId)
        {
            _employeeId = employeeId;
            Theme.Apply(this); // dialog under an MDI shell: mirrored RTL layout works here
            Text = "ملف الموظف";
            ClientSize = new Size(1150, 720);
            StartPosition = FormStartPosition.CenterParent;

            // ---- Header: identity + status pill + the gated edit button. ----
            Panel header = new Panel();
            Theme.StyleHeader(header);
            header.Dock = DockStyle.Top;
            header.Height = 44;

            _lblTitle = new Label();
            _lblTitle.Text = "ملف الموظف";
            _lblTitle.Dock = DockStyle.Fill;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.ForeColor = Theme.HeaderTextColor;
            _lblTitle.Font = Theme.Font(11.5f);

            _btnEdit = new Button();
            _btnEdit.Text = "تعديل البيانات…";
            _btnEdit.Dock = DockStyle.Left;
            _btnEdit.Width = 120;
            _btnEdit.Height = 30;
            _btnEdit.Enabled = AppContext.HasPermission("Employees.Edit");
            _btnEdit.Click += OnEditClick;

            _lblStatusPill = new Label();
            _lblStatusPill.Text = "";
            _lblStatusPill.Dock = DockStyle.Left;
            _lblStatusPill.Width = 110;
            _lblStatusPill.TextAlign = ContentAlignment.MiddleCenter;
            _lblStatusPill.ForeColor = Color.White;
            _lblStatusPill.Font = Theme.Font(9.5f);

            // Reverse z-order docking: the pill and the button claim the left
            // edge (the visual right under the mirrored layout), the title fills.
            header.Controls.Add(_lblTitle);
            header.Controls.Add(_btnEdit);
            header.Controls.Add(_lblStatusPill);

            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;

            BuildBasicTab();
            BuildJobTab();
            BuildStructureTab();
            BuildHistoryTabs();
            BuildScheduleTab();
            BuildAttendanceTab();
            BuildLeavesTab();
            BuildMissionsTab();
            BuildPenaltiesTab();
            BuildDocumentsTab();

            Controls.Add(_tabs);
            Controls.Add(header);

            Shown += delegate { LoadAll(); };
        }

        // ==================================================================
        // Loading
        // ==================================================================

        private void LoadAll()
        {
            _historyRows = null;
            try
            {
                _employee = EmployeeBLL.GetById(_employeeId);
            }
            catch (Exception unexpected)
            {
                _employee = null;
                Logger.LogError(unexpected, "FrmEmployeeFile.LoadAll");
            }
            if (_employee == null)
            {
                _lblTitle.Text = "ملف الموظف: غير موجود";
                _lblStatusPill.Text = "";
                _lblStatusPill.BackColor = Theme.StatusBad;
                _tabs.Enabled = false;
                return;
            }
            _lblTitle.Text = "ملف الموظف: " + (_employee.FullNameAr ?? _employee.FullNameEn) +
                " — رقم " + (_employee.EmployeeCode ?? "");
            UpdateStatusPill();

            try
            {
                LoadLookups();
            }
            catch (Exception unexpected)
            {
                // Structure tabs degrade to dashes; the file itself stays usable.
                Logger.LogError(unexpected, "FrmEmployeeFile.LoadLookups");
            }

            RunTabLoad("FrmEmployeeFile.LoadBasicTab", null, LoadBasicTab);
            RunTabLoad("FrmEmployeeFile.LoadJobTab", null, LoadJobTab);
            RunTabLoad("FrmEmployeeFile.LoadStructureTab", null, LoadStructureTab);
            RunTabLoad("FrmEmployeeFile.LoadScheduleTab", null, LoadScheduleTab);
            if (_tabHistory.Enabled)
            {
                RunTabLoad("FrmEmployeeFile.LoadLifecycleHistory", _errHistory, LoadLifecycleHistory);
            }
            if (_tabChanges.Enabled)
            {
                RunTabLoad("FrmEmployeeFile.LoadChangesHistory", _errChanges, LoadChangesHistory);
            }
            if (_tabAttendance.Enabled)
            {
                RunTabLoad("FrmEmployeeFile.LoadAttendance", _errAttendance, BindAttendance);
            }
            if (_tabLeaves.Enabled)
            {
                RunTabLoad("FrmEmployeeFile.LoadLeavesTab", _errLeaves, LoadLeavesTab);
            }
            if (_tabMissions.Enabled)
            {
                RunTabLoad("FrmEmployeeFile.LoadMissionsTab", _errMissions, LoadMissionsTab);
            }
            if (_tabPenalties.Enabled)
            {
                RunTabLoad("FrmEmployeeFile.LoadPenaltiesTab", _errPenalties, LoadPenaltiesTab);
            }
            RunTabLoad("FrmEmployeeFile.LoadDocuments", _errDocuments, LoadDocuments);
        }

        /// <summary>Wireframe rule 4: a failing section shows its error INSIDE the
        /// section only - it never takes the whole file down.</summary>
        private void RunTabLoad(string context, Label errorLabel, Action work)
        {
            try
            {
                if (errorLabel != null)
                {
                    errorLabel.Text = "";
                    errorLabel.Height = 0;
                }
                work();
            }
            catch (BusinessException expected)
            {
                if (errorLabel != null)
                {
                    errorLabel.Text = expected.Message;
                    errorLabel.Height = 30;
                }
                else
                {
                    Logger.LogError(expected, context);
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, context);
                if (errorLabel != null)
                {
                    errorLabel.Text = "تعذر تحميل هذا القسم. راجع السجلات.";
                    errorLabel.Height = 30;
                }
            }
        }

        private void LoadLookups()
        {
            _companyNames = new Dictionary<int, string>();
            foreach (Company company in OrganizationBLL.Companies(true))
            {
                _companyNames[company.CompanyId] = company.CompanyNameAr ?? company.CompanyCode;
            }
            _branchNames = new Dictionary<int, string>();
            foreach (Branch branch in OrganizationBLL.Branches(true))
            {
                _branchNames[branch.BranchId] = branch.BranchName ?? branch.BranchCode;
            }
            _departmentNames = new Dictionary<int, string>();
            foreach (Department department in OrganizationBLL.Departments(false))
            {
                _departmentNames[department.DepartmentId] = department.DepartmentName;
            }
            _sectionNames = new Dictionary<int, string>();
            foreach (Section section in OrganizationBLL.Sections(null, false))
            {
                _sectionNames[section.SectionId] = section.SectionName;
            }
            _jobTitleNames = new Dictionary<int, string>();
            foreach (JobTitle jobTitle in OrganizationBLL.JobTitles(false))
            {
                _jobTitleNames[jobTitle.JobTitleId] = jobTitle.TitleName;
            }
        }

        private string LookupName(Dictionary<int, string> map, int? id)
        {
            if (id == null || map == null || !map.ContainsKey(id.Value))
            {
                return null;
            }
            return map[id.Value];
        }

        private void UpdateStatusPill()
        {
            string status = _employee.IsDeleted == true ? EmployeeBLL.StatusArchived : _employee.Status;
            _lblStatusPill.Text = TranslateEmployeeStatus(status);
            if (string.Equals(status, EmployeeBLL.StatusActive, StringComparison.Ordinal))
            {
                _lblStatusPill.BackColor = Theme.StatusOk;
            }
            else if (string.Equals(status, EmployeeBLL.StatusSuspended, StringComparison.Ordinal))
            {
                _lblStatusPill.BackColor = Theme.StatusWarn;
            }
            else
            {
                _lblStatusPill.BackColor = Theme.StatusBad;
            }
        }

        private static string TranslateEmployeeStatus(string status)
        {
            if (string.Equals(status, EmployeeBLL.StatusActive, StringComparison.Ordinal))
            {
                return "على رأس العمل";
            }
            if (string.Equals(status, EmployeeBLL.StatusSuspended, StringComparison.Ordinal))
            {
                return "موقوف";
            }
            if (string.Equals(status, EmployeeBLL.StatusArchived, StringComparison.Ordinal))
            {
                return "مؤرشف";
            }
            return status;
        }

        private void OnEditClick(object sender, EventArgs args)
        {
            using (FrmEmployeeEdit dialog = new FrmEmployeeEdit(_employeeId))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    LoadAll();
                }
            }
        }

        // ==================================================================
        // Sections 1-3: basic / job / structure (display from Employee + BLL)
        // ==================================================================

        private void BuildBasicTab()
        {
            TabPage tab = new TabPage("أساسي");
            TableLayoutPanel info = BuildInfoPanel();
            AddInfoRow(info, "الاسم بالعربية", null);
            AddInfoRow(info, "الاسم بالإنجليزية", null);
            AddInfoRow(info, "الرقم الوظيفي", null);
            AddInfoRow(info, "الرقم القومي", null);
            AddInfoRow(info, "النوع", null);
            AddInfoRow(info, "تاريخ الميلاد", null);
            AddInfoRow(info, "تاريخ التعيين", null);
            AddInfoRow(info, "تاريخ مباشرة العمل", null);
            AddInfoRow(info, "الهاتف", null);
            AddInfoRow(info, "البريد الإلكتروني", null);
            AddInfoRow(info, "العنوان", null);
            AddInfoRow(info, "ملاحظات", null);
            AddInfoRow(info, "أُنشئ بواسطة", null);
            AddInfoRow(info, "آخر تحديث", null);

            PictureBox photo = new PictureBox();
            photo.SizeMode = PictureBoxSizeMode.Zoom;
            photo.BorderStyle = BorderStyle.FixedSingle;
            photo.Dock = DockStyle.Left;
            photo.Width = 150;

            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            host.Controls.Add(info);
            host.Controls.Add(photo);
            tab.Controls.Add(host);
            tab.Tag = photo;
            _tabs.TabPages.Add(tab);
        }

        private void LoadBasicTab()
        {
            TableLayoutPanel info = (TableLayoutPanel)((Panel)_tabs.TabPages[0].Controls[0]).Controls[0];
            PictureBox photo = (PictureBox)_tabs.TabPages[0].Tag;
            SetInfoValue(info, 0, _employee.FullNameAr);
            SetInfoValue(info, 1, _employee.FullNameEn);
            SetInfoValue(info, 2, _employee.EmployeeCode);
            SetInfoValue(info, 3, _employee.NationalId);
            SetInfoValue(info, 4, _employee.Gender);
            SetInfoValue(info, 5, FormatDate(_employee.BirthDate));
            SetInfoValue(info, 6, FormatDate(_employee.HireDate));
            SetInfoValue(info, 7, FormatDate(_employee.FirstWorkDate));
            SetInfoValue(info, 8, _employee.Phone);
            SetInfoValue(info, 9, _employee.Email);
            SetInfoValue(info, 10, _employee.Address);
            SetInfoValue(info, 11, _employee.Notes);
            SetInfoValue(info, 12, UserNames.For(_employee.CreatedBy) + " في " + FormatDateTime(_employee.CreatedAt));
            SetInfoValue(info, 13, UserNames.For(_employee.UpdatedBy) + " في " + FormatDateTime(_employee.UpdatedAt));
            LoadPhoto(photo, _employee.PhotoPath);
        }

        private void BuildJobTab()
        {
            TabPage tab = new TabPage("وظيفي");
            TableLayoutPanel info = BuildInfoPanel();
            AddInfoRow(info, "نوع التعاقد", null);
            AddInfoRow(info, "تاريخ نهاية العقد", null);
            AddInfoRow(info, "تاريخ التعيين النظري", null);
            AddInfoRow(info, "تاريخ حفظ الحقوق", null);
            AddInfoRow(info, "المسمى الوظيفي", null);
            AddInfoRow(info, "المسمى الفعلي", null);
            AddInfoRow(info, "رقم البصمة", null);
            AddInfoRow(info, "ساعات العقد", null);
            if (AppContext.HasPermission("Employees.Edit"))
            {
                // Salary is an edit-screen field: shown only to Employees.Edit
                // holders so the read-only file never widens salary exposure.
                AddInfoRow(info, "الراتب", null);
            }
            tab.Controls.Add(info);
            tab.Tag = info;
            _tabs.TabPages.Add(tab);
        }

        private void LoadJobTab()
        {
            TableLayoutPanel info = (TableLayoutPanel)_tabs.TabPages[1].Tag;
            SetInfoValue(info, 0, _employee.EmploymentType);
            SetInfoValue(info, 1, FormatDate(_employee.EndDate));
            SetInfoValue(info, 2, FormatDate(_employee.NominalHireDate));
            SetInfoValue(info, 3, FormatDate(_employee.JobKeepDate));
            SetInfoValue(info, 4, LookupName(_jobTitleNames, _employee.JobTitleId));
            SetInfoValue(info, 5, LookupName(_jobTitleNames, _employee.ActualJobId));
            SetInfoValue(info, 6, _employee.DeviceEnrollNumber);
            SetInfoValue(info, 7, _employee.ContractHours == null ? null :
                _employee.ContractHours.Value.ToString("0.##") + " ساعة");
            if (AppContext.HasPermission("Employees.Edit"))
            {
                SetInfoValue(info, 8, _employee.Salary == null ? null : _employee.Salary.Value.ToString("0.##"));
            }
        }

        private void BuildStructureTab()
        {
            TabPage tab = new TabPage("هيكل تنظيمي");
            TableLayoutPanel info = BuildInfoPanel();
            AddInfoRow(info, "الشركة", null);
            AddInfoRow(info, "الفرع", null);
            AddInfoRow(info, "القسم", null);
            AddInfoRow(info, "القطاع", null);
            tab.Controls.Add(info);
            tab.Tag = info;
            _tabs.TabPages.Add(tab);
        }

        private void LoadStructureTab()
        {
            TableLayoutPanel info = (TableLayoutPanel)_tabs.TabPages[2].Tag;
            SetInfoValue(info, 0, LookupName(_companyNames, _employee.CompanyId));
            SetInfoValue(info, 1, LookupName(_branchNames, _employee.BranchId));
            SetInfoValue(info, 2, LookupName(_departmentNames, _employee.DepartmentId));
            SetInfoValue(info, 3, LookupName(_sectionNames, _employee.SectionId));
        }

        // ==================================================================
        // Sections 4 + 11: lifecycle history / full change log (one store,
        // two views per the approved wireframe - history is never replaced
        // by current values, blueprint 5.2 verbatim)
        // ==================================================================

        private void BuildHistoryTabs()
        {
            string[] historyKeys = new string[] { "Employees.History", "Employees.Add",
                "Employees.Edit", "Employees.Archive", "Employees.Delete" };
            bool canSee = AppContext.HasAnyPermission(historyKeys);

            _tabHistory = new TabPage("تاريخ وظيفي");
            _tabHistory.Enabled = canSee;
            _gridLifecycle = BuildGrid();
            _errHistory = BuildErrorLabel();
            AddHistoryColumns(_gridLifecycle);
            _lblEmptyLifecycle = ListScreens.CreateEmptyLabel("لا يوجد تاريخ وظيفي لهذا الموظف.");
            _tabHistory.Controls.Add(_gridLifecycle);
            _tabHistory.Controls.Add(_lblEmptyLifecycle);
            _tabHistory.Controls.Add(_errHistory);
            _tabs.TabPages.Add(_tabHistory);

            _tabChanges = new TabPage("سجل التغييرات");
            _tabChanges.Enabled = canSee;
            _gridChanges = BuildGrid();
            _errChanges = BuildErrorLabel();
            AddHistoryColumns(_gridChanges);
            _lblEmptyChanges = ListScreens.CreateEmptyLabel("لا يوجد سجل تغييرات لهذا الموظف.");
            _tabChanges.Controls.Add(_gridChanges);
            _tabChanges.Controls.Add(_lblEmptyChanges);
            _tabChanges.Controls.Add(_errChanges);
            _tabs.TabPages.Add(_tabChanges);
        }

        private List<EmployeeHistory> HistoryRows()
        {
            if (_historyRows == null)
            {
                _historyRows = EmployeeHistoryBLL.GetForEmployee(_employeeId, 1000);
            }
            return _historyRows;
        }

        private static bool IsLifecycleType(string changeType)
        {
            return string.Equals(changeType, "StatusChange", StringComparison.Ordinal) ||
                   string.Equals(changeType, "Archive", StringComparison.Ordinal) ||
                   string.Equals(changeType, "Unarchive", StringComparison.Ordinal);
        }

        private void LoadLifecycleHistory()
        {
            _gridLifecycle.Rows.Clear();
            foreach (EmployeeHistory row in HistoryRows())
            {
                if (IsLifecycleType(row.ChangeType))
                {
                    AddHistoryRow(_gridLifecycle, row);
                }
            }
            ListScreens.UpdateEmpty(_lblEmptyLifecycle, _gridLifecycle, _gridLifecycle.Rows.Count);
        }

        private void LoadChangesHistory()
        {
            _gridChanges.Rows.Clear();
            foreach (EmployeeHistory row in HistoryRows())
            {
                AddHistoryRow(_gridChanges, row);
            }
            ListScreens.UpdateEmpty(_lblEmptyChanges, _gridChanges, _gridChanges.Rows.Count);
        }

        private static void AddHistoryColumns(DataGridView grid)
        {
            AddColumn(grid, "ChangeDate", "التاريخ والوقت", 130);
            AddColumn(grid, "ChangeType", "نوع التغيير", 110);
            AddColumn(grid, "FieldName", "الحقل", 140);
            AddColumn(grid, "OldValue", "القيمة السابقة", 160);
            AddColumn(grid, "NewValue", "القيمة الجديدة", 160);
            AddColumn(grid, "ChangedBy", "بواسطة مستخدم", 100);
        }

        private static void AddHistoryRow(DataGridView grid, EmployeeHistory row)
        {
            grid.Rows.Add(
                row.ChangeDate == null ? "" : row.ChangeDate.Value.ToString("yyyy-MM-dd HH:mm"),
                FrmEmployeeHistory.TranslateChangeType(row.ChangeType),
                row.FieldName ?? "",
                row.OldValue ?? "",
                row.NewValue ?? "",
                UserNames.For(row.ChangedBy));
        }

        // ==================================================================
        // Section 5: work time & shifts (display only; the monthly assignment
        // stays in the monthly-schedule screen - documented deferral)
        // ==================================================================

        private void BuildScheduleTab()
        {
            TabPage tab = new TabPage("دوام وورديات");
            Label note = new Label();
            note.Text = "إسناد الورديات الشهري يُدار من شاشة الجدول الشهري (الجداول والدوام) ولا يُضمَّن داخل الملف في هذه المرحلة.";
            note.Dock = DockStyle.Top;
            note.Height = 30;
            note.TextAlign = ContentAlignment.MiddleLeft;
            note.ForeColor = Theme.StatusWarn;

            TableLayoutPanel info = BuildInfoPanel();
            AddInfoRow(info, "مجموعة الورديات", null);
            AddInfoRow(info, "ساعات العقد", null);
            tab.Tag = info;
            tab.Controls.Add(info);
            tab.Controls.Add(note);
            _tabs.TabPages.Add(tab);
        }

        private void LoadScheduleTab()
        {
            TableLayoutPanel info = (TableLayoutPanel)_tabs.TabPages[4].Tag;
            SetInfoValue(info, 0, _employee.ShiftGroupCode);
            SetInfoValue(info, 1, _employee.ContractHours == null ? null :
                _employee.ContractHours.Value.ToString("0.##") + " ساعة");
        }

        // ==================================================================
        // Section 6: attendance results (read-only view of engine output)
        // ==================================================================

        private void BuildAttendanceTab()
        {
            _tabAttendance = new TabPage("حضور وانصراف");
            _tabAttendance.Enabled = AppContext.HasAnyPermission(new string[]
                { "Attendance.Engine", "Attendance.Edit", "Reports.View" });

            _gridAttendance = BuildGrid();
            AddColumn(_gridAttendance, "AttDate", "التاريخ", 90);
            AddColumn(_gridAttendance, "ShiftCode", "الوردية", 80);
            AddColumn(_gridAttendance, "StartTime", "البداية", 70);
            AddColumn(_gridAttendance, "EndTime", "النهاية", 70);
            AddColumn(_gridAttendance, "Status", "الحالة", 100);
            AddColumn(_gridAttendance, "MinutesWorked", "دقائق العمل", 80);
            AddColumn(_gridAttendance, "LateMinutes", "تأخير (د)", 70);
            AddColumn(_gridAttendance, "EarlyLeaveMinutes", "انصراف مبكر (د)", 90);
            AddColumn(_gridAttendance, "OvertimeMin", "إضافي (د)", 70);
            AddColumn(_gridAttendance, "Manual", "تعديل يدوي", 70);

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Top;
            bar.Height = 40;
            bar.BackColor = Theme.ToolbarColor;
            // FlowLayoutPanel: RTL=Yes (inherited) already reverses the flow.
            bar.FlowDirection = FlowDirection.LeftToRight;
            bar.Padding = new Padding(6, 6, 6, 2);

            Label lblYear = new Label();
            lblYear.Text = "سنة:";
            lblYear.AutoSize = true;
            lblYear.Margin = new Padding(6, 8, 3, 0);

            _numAttYear = new NumericUpDown();
            _numAttYear.Minimum = 2000;
            _numAttYear.Maximum = 2100;
            _numAttYear.Value = DateTime.Today.Year;
            _numAttYear.Width = 70;

            Label lblMonth = new Label();
            lblMonth.Text = "الشهر:";
            lblMonth.AutoSize = true;
            lblMonth.Margin = new Padding(8, 8, 3, 0);

            _cboAttMonth = new ComboBox();
            _cboAttMonth.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboAttMonth.Width = 110;
            foreach (string month in MonthNames)
            {
                _cboAttMonth.Items.Add(month);
            }
            _cboAttMonth.SelectedIndex = DateTime.Today.Month - 1;

            Button btnShow = new Button();
            btnShow.Text = "عرض";
            btnShow.Height = 28;
            btnShow.Click += delegate { RunTabLoad("FrmEmployeeFile.BindAttendance", _errAttendance, BindAttendance); };

            bar.Controls.Add(lblYear);
            bar.Controls.Add(_numAttYear);
            bar.Controls.Add(lblMonth);
            bar.Controls.Add(_cboAttMonth);
            bar.Controls.Add(btnShow);

            _lblAttCount = ListScreens.CreateCountLabel();
            bar.Controls.Add(_lblAttCount);

            _errAttendance = BuildErrorLabel();
            _lblEmptyAtt = ListScreens.CreateEmptyLabel("لا توجد سجلات حضور للشهر المحدد.");
            _tabAttendance.Controls.Add(_gridAttendance);
            _tabAttendance.Controls.Add(_lblEmptyAtt);
            _tabAttendance.Controls.Add(bar);
            _tabAttendance.Controls.Add(_errAttendance);
            _tabs.TabPages.Add(_tabAttendance);
        }

        private void BindAttendance()
        {
            int year = (int)_numAttYear.Value;
            int month = _cboAttMonth.SelectedIndex + 1;
            DateTime from = new DateTime(year, month, 1);
            DateTime to = from.AddMonths(1).AddDays(-1);
            List<AttendanceView> rows = AttendanceBLL.Browse(from, to, _employeeId, null);
            _gridAttendance.Rows.Clear();
            foreach (AttendanceView row in rows)
            {
                _gridAttendance.Rows.Add(
                    row.AttDate == null ? "" : row.AttDate.Value.ToString("yyyy-MM-dd"),
                    row.ShiftCode ?? "",
                    row.StartTime == null ? "" : row.StartTime.Value.ToString("HH:mm"),
                    row.EndTime == null ? "" : row.EndTime.Value.ToString("HH:mm"),
                    TranslateAttendanceStatus(row.Status),
                    row.MinutesWorked == null ? "" : row.MinutesWorked.Value.ToString(),
                    row.LateMinutes == null ? "" : row.LateMinutes.Value.ToString(),
                    row.EarlyLeaveMinutes == null ? "" : row.EarlyLeaveMinutes.Value.ToString(),
                    row.OvertimeMin == null ? "" : row.OvertimeMin.Value.ToString(),
                    row.IsManuallyChg == true ? "نعم" : "");
            }
            ListScreens.UpdateCount(_lblAttCount, _gridAttendance.Rows.Count);
            ListScreens.UpdateEmpty(_lblEmptyAtt, _gridAttendance, _gridAttendance.Rows.Count);
        }

        private static string TranslateAttendanceStatus(string status)
        {
            if (string.Equals(status, "Present", StringComparison.Ordinal)) { return "حاضر"; }
            if (string.Equals(status, "Late", StringComparison.Ordinal)) { return "متأخر"; }
            if (string.Equals(status, "EarlyLeave", StringComparison.Ordinal)) { return "انصراف مبكر"; }
            if (string.Equals(status, "Absent", StringComparison.Ordinal)) { return "غائب"; }
            if (string.Equals(status, "MissingPunch", StringComparison.Ordinal)) { return "بصمة ناقصة"; }
            if (string.Equals(status, "Leave", StringComparison.Ordinal)) { return "إجازة"; }
            if (string.Equals(status, "Mission", StringComparison.Ordinal)) { return "مأمورية"; }
            if (string.Equals(status, "Holiday", StringComparison.Ordinal)) { return "عطلة رسمية"; }
            if (string.Equals(status, "WeeklyRest", StringComparison.Ordinal)) { return "راحة أسبوعية"; }
            return status;
        }

        // ==================================================================
        // Section 7: leaves & balances
        // ==================================================================

        private void BuildLeavesTab()
        {
            _tabLeaves = new TabPage("إجازات وأرصدة");
            _tabLeaves.Enabled = AppContext.HasAnyPermission(new string[]
                { "Leaves.Approve", "Leave.Create", "Leaves.Edit", "Leaves.Balances" });

            _gridBalances = BuildGrid();
            AddColumn(_gridBalances, "TypeName", "نوع الإجازة", 160);
            AddColumn(_gridBalances, "QuotaDays", "الرصيد السنوي", 90);
            AddColumn(_gridBalances, "UsedDays", "المستخدم", 80);
            AddColumn(_gridBalances, "YearRemaining", "المتاح للسنة", 90);
            AddColumn(_gridBalances, "CarryOverDays", "مرحَّل من سابقة", 100);
            AddColumn(_gridBalances, "TotalAvailable", "الإجمالي المتاح", 100);

            _gridLeaves = BuildGrid();
            AddColumn(_gridLeaves, "TypeName", "النوع", 120);
            AddColumn(_gridLeaves, "StartDate", "من", 90);
            AddColumn(_gridLeaves, "EndDate", "إلى", 90);
            AddColumn(_gridLeaves, "DaysCount", "الأيام", 70);
            AddColumn(_gridLeaves, "Status", "الحالة", 90);
            AddColumn(_gridLeaves, "ApprovedBy", "اعتمدها", 100);
            AddColumn(_gridLeaves, "Reason", "السبب", 160);

            Label lblBalances = BuildSectionLabel("أرصدة السنة المالية الحالية");
            Label lblRequests = BuildSectionLabel("طلبات الإجازات");

            Panel top = new Panel();
            top.Dock = DockStyle.Fill;
            _lblEmptyBalances = ListScreens.CreateEmptyLabel("لا توجد أرصدة إجازات لهذا الموظف.");
            top.Controls.Add(_gridBalances);
            top.Controls.Add(_lblEmptyBalances);
            top.Controls.Add(lblBalances);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            _lblEmptyLeaves = ListScreens.CreateEmptyLabel("لا توجد طلبات إجازة لهذا الموظف.");
            bottom.Controls.Add(_gridLeaves);
            bottom.Controls.Add(_lblEmptyLeaves);
            bottom.Controls.Add(lblRequests);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            layout.Controls.Add(top, 0, 0);
            layout.Controls.Add(bottom, 0, 1);

            _errLeaves = BuildErrorLabel();
            _tabLeaves.Controls.Add(layout);
            _tabLeaves.Controls.Add(_errLeaves);
            _tabs.TabPages.Add(_tabLeaves);
        }

        private void LoadLeavesTab()
        {
            int year = LeaveBLL.BalanceYearFor(DateTime.Today);
            List<LeaveBalanceView> balances = LeaveBLL.BalanceGrid(_employeeId, year);
            _gridBalances.Rows.Clear();
            foreach (LeaveBalanceView balance in balances)
            {
                _gridBalances.Rows.Add(
                    balance.TypeName ?? balance.TypeCode ?? "",
                    balance.QuotaDays.ToString("0.##"),
                    balance.UsedDays.ToString("0.##"),
                    balance.YearRemaining.ToString("0.##"),
                    balance.CarryOverDays.ToString("0.##"),
                    balance.TotalAvailable.ToString("0.##"));
            }
            ListScreens.UpdateEmpty(_lblEmptyBalances, _gridBalances, _gridBalances.Rows.Count);
            List<LeaveRequestView> requests = LeaveBLL.Search(null, _employeeId, null, null);
            _gridLeaves.Rows.Clear();
            foreach (LeaveRequestView request in requests)
            {
                _gridLeaves.Rows.Add(
                    request.TypeName ?? "",
                    FormatDate(request.StartDate),
                    FormatDate(request.EndDate),
                    request.DaysCount == null ? "" : request.DaysCount.Value.ToString("0.##"),
                    TranslateLeaveStatus(request.Status),
                    UserNames.For(request.ApprovedBy),
                    request.Reason ?? "");
            }
            ListScreens.UpdateEmpty(_lblEmptyLeaves, _gridLeaves, _gridLeaves.Rows.Count);
        }

        private static string TranslateLeaveStatus(string status)
        {
            if (string.Equals(status, LeaveBLL.StatusApproved, StringComparison.Ordinal)) { return "معتمد"; }
            if (string.Equals(status, LeaveBLL.StatusRejected, StringComparison.Ordinal)) { return "مرفوض"; }
            if (string.Equals(status, LeaveBLL.StatusPending, StringComparison.Ordinal)) { return "معلَّق"; }
            if (string.Equals(status, LeaveWorkflowBLL.StatusPosted, StringComparison.Ordinal)) { return "مُرحَّل"; }
            if (string.Equals(status, LeaveWorkflowBLL.StatusCancelled, StringComparison.Ordinal)) { return "ملغى"; }
            return status;
        }

        // ==================================================================
        // Section 8: missions & hourly permissions
        // ==================================================================

        private void BuildMissionsTab()
        {
            _tabMissions = new TabPage("مأموريات وأذونات");
            _tabMissions.Enabled = AppContext.HasAnyPermission(new string[]
                { "Missions.Approve", "Mission.Create", "Leaves.Permissions", "Leaves.Approve" });

            _gridMissions = BuildGrid();
            AddColumn(_gridMissions, "StartDate", "من", 90);
            AddColumn(_gridMissions, "StartTime", "ساعة البدء", 80);
            AddColumn(_gridMissions, "EndDate", "إلى", 90);
            AddColumn(_gridMissions, "EndTime", "ساعة الانتهاء", 80);
            AddColumn(_gridMissions, "Location", "الموقع", 120);
            AddColumn(_gridMissions, "Purpose", "الغرض", 150);
            AddColumn(_gridMissions, "Status", "الحالة", 80);
            AddColumn(_gridMissions, "ApprovedBy", "اعتمدها", 90);

            _gridPermissions = BuildGrid();
            AddColumn(_gridPermissions, "PermissionDate", "التاريخ", 90);
            AddColumn(_gridPermissions, "Hours", "الساعات", 70);
            AddColumn(_gridPermissions, "Status", "الحالة", 80);
            AddColumn(_gridPermissions, "DeductMode", "نمط الخصم", 90);
            AddColumn(_gridPermissions, "DeductedDays", "أيام مخصومة", 90);
            AddColumn(_gridPermissions, "Reason", "السبب", 160);

            Label lblMissions = BuildSectionLabel("المأموريات");
            Label lblPermissions = BuildSectionLabel("الأذونات بالساعات");

            Panel top = new Panel();
            top.Dock = DockStyle.Fill;
            _lblEmptyMissions = ListScreens.CreateEmptyLabel("لا توجد مهمات لهذا الموظف.");
            top.Controls.Add(_gridMissions);
            top.Controls.Add(_lblEmptyMissions);
            top.Controls.Add(lblMissions);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            _lblEmptyPermissions = ListScreens.CreateEmptyLabel("لا توجد أذونات بالساعات لهذا الموظف.");
            bottom.Controls.Add(_gridPermissions);
            bottom.Controls.Add(_lblEmptyPermissions);
            bottom.Controls.Add(lblPermissions);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.Controls.Add(top, 0, 0);
            layout.Controls.Add(bottom, 0, 1);

            _errMissions = BuildErrorLabel();
            _tabMissions.Controls.Add(layout);
            _tabMissions.Controls.Add(_errMissions);
            _tabs.TabPages.Add(_tabMissions);
        }

        private void LoadMissionsTab()
        {
            List<MissionView> missions = MissionBLL.Search(null, _employeeId, null, null);
            _gridMissions.Rows.Clear();
            foreach (MissionView mission in missions)
            {
                _gridMissions.Rows.Add(
                    FormatDate(mission.StartDate),
                    mission.StartTime ?? "",
                    FormatDate(mission.EndDate),
                    mission.EndTime ?? "",
                    mission.Location ?? "",
                    mission.Purpose ?? "",
                    TranslateSimpleStatus(mission.Status),
                    UserNames.For(mission.ApprovedBy));
            }
            ListScreens.UpdateEmpty(_lblEmptyMissions, _gridMissions, _gridMissions.Rows.Count);
            List<LeavePermission> permissions = LeavePermissionBLL.List(_employeeId, null, null);
            _gridPermissions.Rows.Clear();
            foreach (LeavePermission permission in permissions)
            {
                _gridPermissions.Rows.Add(
                    FormatDate(permission.PermissionDate),
                    permission.Hours == null ? "" : permission.Hours.Value.ToString("0.##"),
                    TranslateSimpleStatus(permission.Status),
                    permission.DeductMode ?? "",
                    permission.DeductedDays == null ? "" : permission.DeductedDays.Value.ToString("0.##"),
                    permission.Reason ?? "");
            }
            ListScreens.UpdateEmpty(_lblEmptyPermissions, _gridPermissions, _gridPermissions.Rows.Count);
        }

        private static string TranslateSimpleStatus(string status)
        {
            if (string.Equals(status, "Approved", StringComparison.Ordinal)) { return "معتمد"; }
            if (string.Equals(status, "Rejected", StringComparison.Ordinal)) { return "مرفوض"; }
            if (string.Equals(status, "Pending", StringComparison.Ordinal)) { return "معلَّق"; }
            return status;
        }

        // ==================================================================
        // Section 9: penalties & overtime
        // ==================================================================

        private void BuildPenaltiesTab()
        {
            _tabPenalties = new TabPage("جزاءات وإضافي");
            _tabPenalties.Enabled = AppContext.HasAnyPermission(new string[]
                { "Penalties.Add", "Attendance.Overtime", "Overtime.Approve", "Attendance.Edit", "Reports.View" });

            _gridPenalties = BuildGrid();
            AddColumn(_gridPenalties, "AttDate", "تاريخ المخالفة", 90);
            AddColumn(_gridPenalties, "PenaltyDate", "تاريخ التسجيل", 90);
            AddColumn(_gridPenalties, "TypeName", "النوع", 120);
            AddColumn(_gridPenalties, "Amount", "المبلغ", 80);
            AddColumn(_gridPenalties, "Reason", "السبب", 160);
            AddColumn(_gridPenalties, "IssuedBy", "صادر عن", 100);

            _gridOvertime = BuildGrid();
            AddColumn(_gridOvertime, "OtDate", "التاريخ", 90);
            AddColumn(_gridOvertime, "Planned", "المخطط", 90);
            AddColumn(_gridOvertime, "Actual", "الفعلي", 90);
            AddColumn(_gridOvertime, "Effective", "الفعّال", 90);
            AddColumn(_gridOvertime, "Rate", "المعامل", 70);
            AddColumn(_gridOvertime, "Source", "المصدر", 100);
            AddColumn(_gridOvertime, "Status", "الحالة", 90);

            Label lblPenalties = BuildSectionLabel("الجزاءات");
            Label lblOvertime = BuildSectionLabel("العمل الإضافي");

            Panel top = new Panel();
            top.Dock = DockStyle.Fill;
            _lblEmptyPenalties = ListScreens.CreateEmptyLabel("لا توجد جزاءات لهذا الموظف.");
            top.Controls.Add(_gridPenalties);
            top.Controls.Add(_lblEmptyPenalties);
            top.Controls.Add(lblPenalties);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            _lblEmptyOvertime = ListScreens.CreateEmptyLabel("لا يوجد عمل إضافي لهذا الموظف.");
            bottom.Controls.Add(_gridOvertime);
            bottom.Controls.Add(_lblEmptyOvertime);
            bottom.Controls.Add(lblOvertime);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.Controls.Add(top, 0, 0);
            layout.Controls.Add(bottom, 0, 1);

            _errPenalties = BuildErrorLabel();
            _tabPenalties.Controls.Add(layout);
            _tabPenalties.Controls.Add(_errPenalties);
            _tabs.TabPages.Add(_tabPenalties);
        }

        private void LoadPenaltiesTab()
        {
            List<PenaltyView> penalties = PenaltyBLL.Search(_employeeId, null, null, null);
            _gridPenalties.Rows.Clear();
            foreach (PenaltyView penalty in penalties)
            {
                _gridPenalties.Rows.Add(
                    FormatDate(penalty.AttDate),
                    FormatDate(penalty.PenaltyDate),
                    PenaltyBLL.TypeName(penalty.TypeCode),
                    penalty.Amount == null ? "" : penalty.Amount.Value.ToString("0.##"),
                    penalty.Reason ?? "",
                    UserNames.For(penalty.IssuedBy));
            }
            ListScreens.UpdateEmpty(_lblEmptyPenalties, _gridPenalties, _gridPenalties.Rows.Count);
            List<OvertimeView> overtimes = OvertimeBLL.Search(null, null, _employeeId, null);
            _gridOvertime.Rows.Clear();
            foreach (OvertimeView overtime in overtimes)
            {
                _gridOvertime.Rows.Add(
                    FormatDate(overtime.OtDate),
                    OvertimeBLL.FormatMinutes(overtime.PlannedMinutes),
                    OvertimeBLL.FormatMinutes(overtime.ActualMinutes),
                    OvertimeBLL.FormatMinutes(overtime.EffectiveMinutes),
                    overtime.Rate == null ? "" : overtime.Rate.Value.ToString("0.##"),
                    overtime.Source ?? "",
                    OvertimeBLL.StatusName(overtime.Status));
            }
            ListScreens.UpdateEmpty(_lblEmptyOvertime, _gridOvertime, _gridOvertime.Rows.Count);
        }

        // ==================================================================
        // Section 10: documents (display; management stays in the
        // FrmEmployeeFiles dialog, gated exactly as there)
        // ==================================================================

        private void BuildDocumentsTab()
        {
            _tabDocuments = new TabPage("مستندات");
            _gridDocuments = BuildGrid();
            AddColumn(_gridDocuments, "FilePath", "الملف", 200);
            AddColumn(_gridDocuments, "Category", "التصنيف", 110);
            AddColumn(_gridDocuments, "Notes", "ملاحظات", 180);
            AddColumn(_gridDocuments, "CreatedAt", "أُنشئ في", 110);
            AddColumn(_gridDocuments, "CreatedBy", "بواسطة", 100);

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Top;
            bar.Height = 40;
            bar.BackColor = Theme.ToolbarColor;
            bar.FlowDirection = FlowDirection.LeftToRight;
            bar.Padding = new Padding(6, 6, 6, 2);

            Button btnManage = new Button();
            btnManage.Text = "إدارة المرفقات…";
            btnManage.Height = 28;
            // Same gate as FrmEmployeeFiles itself (dialog-level HasAnyPermission).
            btnManage.Enabled = AppContext.HasAnyPermission(new string[] { "Employees.Edit", "Employees.Files" });
            btnManage.Click += OnManageFilesClick;

            bar.Controls.Add(btnManage);

            _errDocuments = BuildErrorLabel();
            _lblEmptyDocs = ListScreens.CreateEmptyLabel("لا توجد مستندات مرفقة لهذا الموظف.");
            _tabDocuments.Controls.Add(_gridDocuments);
            _tabDocuments.Controls.Add(_lblEmptyDocs);
            _tabDocuments.Controls.Add(bar);
            _tabDocuments.Controls.Add(_errDocuments);
            _tabs.TabPages.Add(_tabDocuments);
        }

        private void LoadDocuments()
        {
            List<EmployeeFile> files = EmployeeFileBLL.List(_employeeId);
            _gridDocuments.Rows.Clear();
            foreach (EmployeeFile file in files)
            {
                _gridDocuments.Rows.Add(
                    Path.GetFileName(file.FilePath ?? ""),
                    file.Category ?? "",
                    file.Notes ?? "",
                    FormatDateTime(file.CreatedAt),
                    UserNames.For(file.CreatedBy));
            }
            ListScreens.UpdateEmpty(_lblEmptyDocs, _gridDocuments, _gridDocuments.Rows.Count);
        }

        private void OnManageFilesClick(object sender, EventArgs args)
        {
            using (FrmEmployeeFiles dialog = new FrmEmployeeFiles(_employeeId,
                _employee.FullNameAr ?? _employee.EmployeeCode))
            {
                dialog.ShowDialog(this);
            }
            RunTabLoad("FrmEmployeeFile.ReloadDocuments", _errDocuments, LoadDocuments);
        }

        // ==================================================================
        // Shared UI helpers
        // ==================================================================

        private static TableLayoutPanel BuildInfoPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.AutoScroll = true;
            panel.ColumnCount = 2;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.Padding = new Padding(10);
            return panel;
        }

        private static void AddInfoRow(TableLayoutPanel panel, string caption, string value)
        {
            Label cap = new Label();
            cap.Text = caption;
            cap.AutoSize = true;
            cap.ForeColor = Theme.BodyTextColor;
            cap.Font = Theme.Font(9.25f);
            cap.Margin = new Padding(6, 5, 10, 2);

            Label val = new Label();
            val.Text = value;
            val.AutoSize = true;
            val.ForeColor = Theme.BodyTextColor;
            val.Font = Theme.Font(9.25f);
            val.Margin = new Padding(6, 5, 10, 2);

            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.Controls.Add(cap, 0, panel.RowCount);
            panel.Controls.Add(val, 1, panel.RowCount);
            panel.RowCount = panel.RowCount + 1;
        }

        /// <summary>Updates the value label of an info row built by AddInfoRow
        /// (the value control sits at column 1 of the requested row).</summary>
        private static void SetInfoValue(TableLayoutPanel panel, int row, string value)
        {
            Control valueControl = panel.GetControlFromPosition(1, row);
            if (valueControl != null)
            {
                valueControl.Text = string.IsNullOrEmpty(value) ? "—" : value;
            }
        }

        private static void LoadPhoto(PictureBox photo, string storedPath)
        {
            if (photo.Image != null)
            {
                Image old = photo.Image;
                photo.Image = null;
                old.Dispose();
            }
            if (string.IsNullOrEmpty(storedPath))
            {
                return;
            }
            try
            {
                string resolved = Path.IsPathRooted(storedPath) ? storedPath :
                    ResolveStoredPath(storedPath);
                if (File.Exists(resolved))
                {
                    // GDI+ keeps using the stream for the image lifetime: read the
                    // bytes and hand the image a private MemoryStream never disposed.
                    byte[] imageBytes = File.ReadAllBytes(resolved);
                    MemoryStream memory = new MemoryStream(imageBytes);
                    photo.Image = Image.FromStream(memory);
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmEmployeeFile.LoadPhoto");
            }
        }

        /// <summary>Resolves a stored relative path against the data folder first,
        /// then the legacy program folder, so pre-2.3.12 files keep loading.</summary>
        private static string ResolveStoredPath(string storedPath)
        {
            string dataRelative = Path.Combine(HR.Helpers.AppContext.DataFolder, storedPath);
            if (File.Exists(dataRelative))
            {
                return dataRelative;
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, storedPath);
        }

        private static Label BuildSectionLabel(string caption)
        {
            Label label = new Label();
            label.Text = caption;
            label.Dock = DockStyle.Top;
            label.Height = 26;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.ForeColor = Theme.BodyTextColor;
            label.Font = Theme.Font(9.5f);
            return label;
        }

        private static Label BuildErrorLabel()
        {
            Label label = new Label();
            label.Dock = DockStyle.Bottom;
            label.Height = 0;
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.ForeColor = Color.White;
            label.BackColor = Theme.StatusBad;
            label.Font = Theme.Font(9.25f);
            return label;
        }

        private static DataGridView BuildGrid()
        {
            DataGridView grid = new DataGridView();
            Theme.StyleGrid(grid);
            grid.Dock = DockStyle.Fill;
            return grid;
        }

        private static void AddColumn(DataGridView grid, string name, string header, int fillWeight)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.Name = name;
            column.HeaderText = header;
            column.FillWeight = fillWeight;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns.Add(column);
        }

        private static string FormatDate(DateTime? date)
        {
            return date == null ? null : date.Value.ToString("yyyy-MM-dd");
        }

        private static string FormatDateTime(DateTime? date)
        {
            return date == null ? null : date.Value.ToString("yyyy-MM-dd HH:mm");
        }
    }
}
