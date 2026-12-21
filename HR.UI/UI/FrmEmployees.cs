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
    /// Employees screen (rule 8): search, filters (free text, department,
    /// section scoped to the chosen department, job title, status, hire date
    /// range), paging,
    /// add/edit, suspend, activate, archive — with permission-aware toolbar
    /// buttons, and the employee file center entry (ENT4b, read-only dialog).
    /// The section/job-title filters feed the existing
    /// EmployeeSearchFilter fields (ENT4a); no new query surface.
    /// </summary>
    public class FrmEmployees : Form
    {
        private DataGridView _grid;
        private TextBox _txtSearch;
        private ComboBox _cboDepartment;
        private ComboBox _cboSection;
        private ComboBox _cboJobTitle;
        private ComboBox _cboStatus;
        private DateTimePicker _dtpHireFrom;
        private DateTimePicker _dtpHireTo;
        private List<Section> _sections;
        private List<Section> _sectionChoices;
        private List<JobTitle> _jobTitles;
        private Button _btnSearch;
        private Button _btnMore;
        private Button _btnAdd;
        private Button _btnEdit;
        private Button _btnSuspend;
        private Button _btnActivate;
        private Button _btnArchive;
        private Button _btnFiles;
        private Button _btnFile;
        private List<Employee> _rows;
        private Dictionary<int, string> _departmentNames;
        private Dictionary<int, string> _jobTitleNames;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmEmployees()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied — RTL flow comes from the containers
            Text = "الموظفون";
            ClientSize = new Size(1040, 620);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "إدارة الموظفين";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 88;
            toolbar.BackColor = Theme.ToolbarColor;
            toolbar.WrapContents = true;
            // FlowLayoutPanel: RTL=Yes (inherited from the form) already reverses the flow;
            // an explicit RightToLeft cancelled that reversal and rendered the bar left-to-right.
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            _txtSearch = new TextBox();
            _txtSearch.Width = 160;
            _txtSearch.Name = "txtSearch";
            _txtSearch.TabIndex = 1;
            _txtSearch.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    Search(null);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            _cboDepartment = new ComboBox();
            _cboDepartment.Width = 150;
            _cboDepartment.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboDepartment.SelectedIndexChanged += delegate { FillSectionChoices(); };

            Label lblSection = new Label();
            lblSection.Text = "القطاع:";
            lblSection.AutoSize = true;
            lblSection.Margin = new Padding(8, 10, 3, 0);

            _cboSection = new ComboBox();
            _cboSection.Width = 150;
            _cboSection.DropDownStyle = ComboBoxStyle.DropDownList;

            Label lblJobTitle = new Label();
            lblJobTitle.Text = "المسمى:";
            lblJobTitle.AutoSize = true;
            lblJobTitle.Margin = new Padding(8, 10, 3, 0);

            _cboJobTitle = new ComboBox();
            _cboJobTitle.Width = 150;
            _cboJobTitle.DropDownStyle = ComboBoxStyle.DropDownList;

            _cboStatus = new ComboBox();
            _cboStatus.Width = 110;
            _cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboStatus.Items.Add("الكل");
            _cboStatus.Items.Add("على رأس العمل");
            _cboStatus.Items.Add("موقوف");
            _cboStatus.Items.Add("مؤرشف");
            _cboStatus.SelectedIndex = 1;

            Label lblHireFrom = new Label();
            lblHireFrom.Text = "التعيين من:";
            lblHireFrom.AutoSize = true;
            lblHireFrom.Margin = new Padding(3, 10, 3, 0);

            _dtpHireFrom = new DateTimePicker();
            _dtpHireFrom.Format = DateTimePickerFormat.Short;
            _dtpHireFrom.Width = 110;
            _dtpHireFrom.ShowCheckBox = true;
            _dtpHireFrom.Margin = new Padding(3, 8, 3, 0);
            _dtpHireFrom.Value = DateTime.Now.Date;
            _dtpHireFrom.Checked = false;

            Label lblHireTo = new Label();
            lblHireTo.Text = "إلى:";
            lblHireTo.AutoSize = true;
            lblHireTo.Margin = new Padding(3, 10, 3, 0);

            _dtpHireTo = new DateTimePicker();
            _dtpHireTo.Format = DateTimePickerFormat.Short;
            _dtpHireTo.Width = 110;
            _dtpHireTo.ShowCheckBox = true;
            _dtpHireTo.Margin = new Padding(3, 8, 3, 0);
            _dtpHireTo.Value = DateTime.Now.Date;
            _dtpHireTo.Checked = false;

            _btnSearch = new Button();
            _btnSearch.Text = "بحث";
            Theme.StyleSecondaryButton(_btnSearch); // phase 08: themed toolbar buttons
            _btnSearch.Click += delegate { Search(null); };

            _btnMore = new Button();
            _btnMore.Text = "تحميل المزيد";
            Theme.StyleSecondaryButton(_btnMore); // phase 08: themed toolbar buttons
            _btnMore.Visible = false;
            _btnMore.Click += delegate { Search(LastRowCode()); };

            _btnAdd = new Button();
            _btnAdd.Text = "إضافة موظف";
            Theme.StyleSecondaryButton(_btnAdd); // phase 08: themed toolbar buttons
            _btnAdd.Click += OnAddClick;

            _btnEdit = new Button();
            _btnEdit.Text = "تعديل";
            Theme.StyleSecondaryButton(_btnEdit); // phase 08: themed toolbar buttons
            _btnEdit.Click += OnEditClick;

            _btnSuspend = new Button();
            _btnSuspend.Text = "إيقاف";
            Theme.StyleSecondaryButton(_btnSuspend); // phase 08: themed toolbar buttons
            _btnSuspend.Click += OnSuspendClick;

            _btnActivate = new Button();
            _btnActivate.Text = "إعادة تفعيل";
            Theme.StyleSecondaryButton(_btnActivate); // phase 08: themed toolbar buttons
            _btnActivate.Click += OnActivateClick;

            _btnArchive = new Button();
            _btnArchive.Text = "أرشفة";
            Theme.StyleSecondaryButton(_btnArchive); // phase 08: themed toolbar buttons
            _btnArchive.Click += OnArchiveClick;

            _btnFiles = new Button();
            _btnFiles.Text = "المرفقات";
            Theme.StyleSecondaryButton(_btnFiles); // phase 08: themed toolbar buttons
            _btnFiles.Click += OnFilesClick;

            _btnFile = new Button();
            _btnFile.Text = "الملف";
            Theme.StyleSecondaryButton(_btnFile); // phase 08: themed toolbar buttons
            _btnFile.Click += OnFileClick;

            toolbar.Controls.Add(_txtSearch);
            toolbar.Controls.Add(_cboDepartment);
            toolbar.Controls.Add(lblSection);
            toolbar.Controls.Add(_cboSection);
            toolbar.Controls.Add(lblJobTitle);
            toolbar.Controls.Add(_cboJobTitle);
            toolbar.Controls.Add(_cboStatus);
            toolbar.Controls.Add(lblHireFrom);
            toolbar.Controls.Add(_dtpHireFrom);
            toolbar.Controls.Add(lblHireTo);
            toolbar.Controls.Add(_dtpHireTo);
            toolbar.Controls.Add(_btnSearch);
            toolbar.Controls.Add(_btnMore);
            toolbar.Controls.Add(_btnAdd);
            toolbar.Controls.Add(_btnEdit);
            toolbar.Controls.Add(_btnSuspend);
            toolbar.Controls.Add(_btnActivate);
            toolbar.Controls.Add(_btnArchive);
            toolbar.Controls.Add(_btnFiles);
            toolbar.Controls.Add(_btnFile);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                {
                    OnEditClick(null, null);
                }
            };

            _lblEmpty = ListScreens.CreateEmptyLabel("لا يوجد موظفون مطابقون لمعايير البحث.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            ApplyPermissionButtons();
            BuildGridContextMenu();
            Shown += delegate { LoadLookups(); Search(null); };
        }

        /// <summary>Right-click grid menu: toolbar operations plus print.</summary>
        private void BuildGridContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.RightToLeft = RightToLeft.Yes;
            menu.Font = Theme.Font(9.5f);
            ToolStripMenuItem add = new ToolStripMenuItem("إضافة موظف");
            add.Click += OnAddClick;
            ToolStripMenuItem edit = new ToolStripMenuItem("تعديل");
            edit.Click += OnEditClick;
            ToolStripMenuItem activate = new ToolStripMenuItem("تفعيل");
            activate.Click += OnActivateClick;
            ToolStripMenuItem suspend = new ToolStripMenuItem("إيقاف");
            suspend.Click += OnSuspendClick;
            ToolStripMenuItem archive = new ToolStripMenuItem("أرشفة");
            archive.Click += OnArchiveClick;
            ToolStripMenuItem files = new ToolStripMenuItem("المرفقات");
            files.Click += OnFilesClick;
            ToolStripMenuItem file = new ToolStripMenuItem("ملف الموظف");
            file.Click += OnFileClick;
            ToolStripMenuItem print = new ToolStripMenuItem("طباعة");
            print.Click += delegate { GridPrintHelper.Print(_grid, "قائمة الموظفين"); };
            menu.Items.Add(add);
            menu.Items.Add(edit);
            menu.Items.Add(activate);
            menu.Items.Add(suspend);
            menu.Items.Add(archive);
            menu.Items.Add(file);
            menu.Items.Add(files);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(print);
            _grid.ContextMenuStrip = menu;
        }

        /// <summary>Opens the read-only employee file center (ENT4b) and
        /// refreshes the list afterwards (the edit dialog inside it can change
        /// the status/suspension shown in the grid).</summary>
        private void OnFileClick(object sender, EventArgs args)
        {
            Employee selected = SelectedEmployee();
            if (selected == null)
            {
                return;
            }
            using (FrmEmployeeFile dialog = new FrmEmployeeFile(selected.EmployeeId))
            {
                dialog.ShowDialog(this);
            }
            Search(null);
        }

        /// <summary>Opens the attachments manager for the selected employee.</summary>
        private void OnFilesClick(object sender, EventArgs args)
        {
            Employee selected = SelectedEmployee();
            if (selected == null)
            {
                return;
            }
            using (FrmEmployeeFiles dialog = new FrmEmployeeFiles(selected.EmployeeId,
                selected.FullNameAr ?? selected.FullNameEn ?? selected.EmployeeCode))
            {
                dialog.ShowDialog(this);
            }
        }

        private void ApplyPermissionButtons()
        {
            _btnAdd.Enabled = AppContext.HasPermission("Employees.Add");
            _btnEdit.Enabled = AppContext.HasPermission("Employees.Edit");
            _btnSuspend.Enabled = AppContext.HasPermission("Employees.Edit");
            _btnActivate.Enabled = AppContext.HasPermission("Employees.Edit");
            _btnArchive.Enabled = AppContext.HasPermission("Employees.Archive");
        }

        private void LoadLookups()
        {
            _cboDepartment.Items.Clear();
            _cboDepartment.Items.Add("كل الأقسام");
            _departmentNames = new Dictionary<int, string>();
            foreach (Department department in OrganizationBLL.Departments(false))
            {
                _cboDepartment.Items.Add(department.DepartmentName);
                _departmentNames[department.DepartmentId] = department.DepartmentName;
            }
            _cboDepartment.SelectedIndex = 0;

            _sections = OrganizationBLL.Sections(null, false);
            _jobTitles = OrganizationBLL.JobTitles(false);
            _cboJobTitle.Items.Clear();
            _cboJobTitle.Items.Add("كل المسميات");
            _jobTitleNames = new Dictionary<int, string>();
            foreach (JobTitle jobTitle in _jobTitles)
            {
                _cboJobTitle.Items.Add(jobTitle.TitleName);
                _jobTitleNames[jobTitle.JobTitleId] = jobTitle.TitleName;
            }
            _cboJobTitle.SelectedIndex = 0;
            FillSectionChoices();
        }

        /// <summary>Id of the department chosen in the filter combo, or null for
        /// "all departments" (index 0) / unresolved. Shared by Search and the
        /// section-choice refill so both read one source of truth.</summary>
        private int? SelectedDepartmentId()
        {
            if (_cboDepartment.SelectedIndex <= 0 || _departmentNames == null)
            {
                return null;
            }
            foreach (KeyValuePair<int, string> pair in _departmentNames)
            {
                if (string.Equals(pair.Value, Convert.ToString(_cboDepartment.SelectedItem), StringComparison.Ordinal))
                {
                    return pair.Key;
                }
            }
            return null;
        }

        /// <summary>Refills the section filter to the sections of the selected
        /// department (all sections when no department is chosen). UI-only
        /// scoping of choices — the search itself stays server-side through
        /// EmployeeSearchFilter.SectionId (already honored by EmployeeDAL).</summary>
        private void FillSectionChoices()
        {
            _cboSection.Items.Clear();
            _cboSection.Items.Add("كل القطاعات");
            _sectionChoices = new List<Section>();
            int? departmentId = SelectedDepartmentId();
            if (_sections != null)
            {
                foreach (Section section in _sections)
                {
                    if (departmentId == null || section.DepartmentId == departmentId)
                    {
                        _cboSection.Items.Add(section.SectionName);
                        _sectionChoices.Add(section);
                    }
                }
            }
            _cboSection.SelectedIndex = 0;
        }

        private string StatusFilterText()
        {
            switch (_cboStatus.SelectedIndex)
            {
                case 1: return EmployeeBLL.StatusActive;
                case 2: return EmployeeBLL.StatusSuspended;
                case 3: return EmployeeBLL.StatusArchived;
                default: return null;
            }
        }

        private string LastRowCode()
        {
            if (_rows == null || _rows.Count == 0)
            {
                return null;
            }
            return _rows[_rows.Count - 1].EmployeeCode;
        }

        private void Search(string lastCode)
        {
            try
            {
                EmployeeSearchFilter filter = new EmployeeSearchFilter();
                filter.Text = _txtSearch.Text;
                filter.DepartmentId = SelectedDepartmentId();
                if (_cboSection.SelectedIndex > 0 && _sectionChoices != null &&
                    _cboSection.SelectedIndex <= _sectionChoices.Count)
                {
                    filter.SectionId = _sectionChoices[_cboSection.SelectedIndex - 1].SectionId;
                }
                if (_cboJobTitle.SelectedIndex > 0 && _jobTitles != null &&
                    _cboJobTitle.SelectedIndex <= _jobTitles.Count)
                {
                    filter.JobTitleId = _jobTitles[_cboJobTitle.SelectedIndex - 1].JobTitleId;
                }
                filter.HireDateFrom = _dtpHireFrom.Checked ? (DateTime?)_dtpHireFrom.Value.Date : null;
                filter.HireDateTo = _dtpHireTo.Checked ? (DateTime?)_dtpHireTo.Value.Date : null;
                filter.Status = StatusFilterText();
                filter.IncludeArchived = string.Equals(filter.Status, EmployeeBLL.StatusArchived, StringComparison.Ordinal) ||
                                         _cboStatus.SelectedIndex == 0;
                filter.LastCode = lastCode;
                List<Employee> rows = EmployeeBLL.Search(filter);
                if (lastCode == null || _rows == null)
                {
                    _rows = rows;
                }
                else
                {
                    _rows.AddRange(rows);
                }
                BindGrid();
                _btnMore.Visible = rows.Count >= 100;
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmEmployees.Search");
                Theme.ShowError("خطأ أثناء تحميل بيانات الموظفين. راجع السجلات للمزيد.");
            }
        }

        private void BindGrid()
        {
            _grid.Columns.Clear();
            _grid.Columns.Add("c0", "الكود");
            _grid.Columns.Add("c1", "الاسم بالعربية");
            _grid.Columns.Add("c2", "الرقم القومي");
            _grid.Columns.Add("c3", "القسم");
            _grid.Columns.Add("c4", "المسمى الوظيفي");
            _grid.Columns.Add("c5", "الهاتف");
            _grid.Columns.Add("c6", "حالة الموظف");
            _grid.Columns.Add("c7", "رقم البصمة");
            _grid.Columns[0].FillWeight = 9;
            _grid.Columns[1].FillWeight = 22;
            _grid.Columns[2].FillWeight = 13;
            _grid.Columns[3].FillWeight = 15;
            _grid.Columns[4].FillWeight = 15;
            _grid.Columns[5].FillWeight = 10;
            _grid.Columns[6].FillWeight = 9;
            _grid.Columns[7].FillWeight = 7;
            _grid.Rows.Clear();
            if (_rows == null)
            {
                ListScreens.UpdateCount(_lblCount, _grid.Rows.Count);
                ListScreens.UpdateEmpty(_lblEmpty, _grid, _grid.Rows.Count);
                return;
            }
            foreach (Employee employee in _rows)
            {
                string department = null;
                if (employee.DepartmentId != null && _departmentNames != null &&
                    _departmentNames.ContainsKey(employee.DepartmentId.Value))
                {
                    department = _departmentNames[employee.DepartmentId.Value];
                }
                string jobTitleName = null;
                if (employee.JobTitleId != null && _jobTitleNames != null &&
                    _jobTitleNames.ContainsKey(employee.JobTitleId.Value))
                {
                    jobTitleName = _jobTitleNames[employee.JobTitleId.Value];
                }
                int index = _grid.Rows.Add(
                    employee.EmployeeCode,
                    employee.FullNameAr,
                    employee.NationalId,
                    department,
                    jobTitleName,
                    employee.Phone,
                    TranslateStatus(employee.IsDeleted == true ? EmployeeBLL.StatusArchived : employee.Status),
                    employee.DeviceEnrollNumber);
                _grid.Rows[index].Tag = employee;
                if (string.Equals(employee.Status, EmployeeBLL.StatusSuspended, StringComparison.Ordinal))
                {
                    _grid.Rows[index].Cells[6].Style.ForeColor = Theme.StatusWarn;
                }
                if (string.Equals(employee.Status, EmployeeBLL.StatusArchived, StringComparison.Ordinal) || employee.IsDeleted == true)
                {
                    _grid.Rows[index].Cells[6].Style.ForeColor = Theme.StatusBad;
                }
            }
            ListScreens.UpdateCount(_lblCount, _grid.Rows.Count);
            ListScreens.UpdateEmpty(_lblEmpty, _grid, _grid.Rows.Count);
        }

        private static string TranslateStatus(string status)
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

        private Employee SelectedEmployee()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Tag == null)
            {
                Theme.ShowInfo("اختر موظفًا من القائمة أولًا.");
                return null;
            }
            return _grid.CurrentRow.Tag as Employee;
        }

        private void OnAddClick(object sender, EventArgs args)
        {
            try
            {
                using (FrmEmployeeEdit dialog = new FrmEmployeeEdit(null))
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        Search(null);
                    }
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmEmployees.OnAddClick");
                Theme.ShowError("حدث خطأ غير متوقع. راجع السجلات.");
            }
        }

        private void OnEditClick(object sender, EventArgs args)
        {
            Employee employee = SelectedEmployee();
            if (employee == null)
            {
                return;
            }
            using (FrmEmployeeEdit dialog = new FrmEmployeeEdit(employee.EmployeeId))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    Search(null);
                }
            }
        }

        private void OnSuspendClick(object sender, EventArgs args)
        {
            Employee employee = SelectedEmployee();
            if (employee == null)
            {
                return;
            }
            if (!Theme.Confirm("إيقاف الموظف '" + employee.EmployeeCode + " - " + employee.FullNameAr + "'؟"))
            {
                return;
            }
            try
            {
                EmployeeBLL.Suspend(employee.EmployeeId, "إيقاف من شاشة الموظفين");
                Search(null);
                Theme.ShowInfo("تم إيقاف الموظف.");
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmEmployees.OnSuspendClick");
                Theme.ShowError("خطأ غير متوقع. راجع السجلات.");
            }
        }

        private void OnActivateClick(object sender, EventArgs args)
        {
            Employee employee = SelectedEmployee();
            if (employee == null)
            {
                return;
            }
            try
            {
                if (employee.IsDeleted == true)
                {
                    EmployeeBLL.Unarchive(employee.EmployeeId, "استعادة من شاشة الموظفين");
                    Search(null);
                    Theme.ShowInfo("تم استعادة الموظف من الأرشفة وإعادته لتاريخ العمل.");
                }
                else
                {
                    EmployeeBLL.Activate(employee.EmployeeId, "تفعيل من شاشة الموظفين");
                    Search(null);
                    Theme.ShowInfo("تم إعادة تفعيل الموظف.");
                }
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmEmployees.OnActivateClick");
                Theme.ShowError("خطأ غير متوقع. راجع السجلات.");
            }
        }

        private void OnArchiveClick(object sender, EventArgs args)
        {
            Employee employee = SelectedEmployee();
            if (employee == null)
            {
                return;
            }
            if (!Theme.Confirm("أرشفة الموظف '" + employee.EmployeeCode + "'؟ سيظهر في التقارير التاريخية ولن يظهر في الجداول والحضور."))
            {
                return;
            }
            try
            {
                EmployeeBLL.Archive(employee.EmployeeId, "أرشفة من شاشة الموظفين");
                Search(null);
                Theme.ShowInfo("تم أرشفة الموظف.");
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmEmployees.OnArchiveClick");
                Theme.ShowError("خطأ غير متوقع. راجع السجلات.");
            }
        }
    }
}
