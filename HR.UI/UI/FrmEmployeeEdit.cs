using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// Employee add/edit screen (rule 5) with all data fields, organization lookups,
    /// date validation and Arabic validation messages handled by EmployeeBLL.
    /// Lookup fields are driven by Dictionary&lt;int,string&gt; per entity (rules 32/33):
    /// each combo binds the real (Id, Name) pairs through BindingSource, so the saved
    /// value is always the entity Id — never an index, a name match, or reflection.
    /// </summary>
    public class FrmEmployeeEdit : Form
    {
        /// <summary>Sentinel entry filling optional lookup combos (Id 0 = empty).</summary>
        private const string OptionNone = "(بدون)";

        private static readonly string[] GenderLabels = new string[] { "ذكر", "أنثى" };
        private static readonly string[] EmploymentTypeLabels = new string[] { "دائم", "عقد مؤقت", "دوام جزئي", "متدرب" };
        private static readonly string[] EmploymentTypeValues = new string[] { "Permanent", "Contract", "PartTime", "Intern" };

        private readonly int? _employeeId;
        private TextBox _txtCode;
        private TextBox _txtNationalId;
        private TextBox _txtNameAr;
        private TextBox _txtNameEn;
        private ComboBox _cboGender;
        private DateTimePicker _dtpBirthDate;
        private DateTimePicker _dtpHireDate;
        private ComboBox _cboCompany;
        private ComboBox _cboBranch;
        private ComboBox _cboDepartment;
        private ComboBox _cboSection;
        private ComboBox _cboJobTitle;
        private ComboBox _cboActualJob;
        private ComboBox _cboStatus;
        private ComboBox _cboQualification;
        private ComboBox _cboEmploymentType;
        private TextBox _txtPhone;
        private TextBox _txtEmail;
        private TextBox _txtAddress;
        private TextBox _txtEnroll;
        private TextBox _txtShiftGroup;
        private NumericUpDown _numContractHours;
        private NumericUpDown _numSalary;
        private TextBox _txtNotes;
        private DateTimePicker _dtpFirstWork;
        private DateTimePicker _dtpNominalHire;
        private DateTimePicker _dtpJobKeep;
        private PictureBox _photoBox;
        private string _photoPath; // stored relative to the app folder (portable)

        // Full lookup dictionaries: real Id -> display name for every entity.
        private Dictionary<int, string> _companyNames;
        private Dictionary<int, string> _branchNames;
        private Dictionary<int, int> _branchCompanies;
        private Dictionary<int, string> _departmentNames;
        private Dictionary<int, string> _sectionNames;
        private Dictionary<int, int> _sectionDepartments;
        private Dictionary<int, string> _jobTitleNames;
        private Dictionary<int, string> _actualJobNames;
        private Dictionary<int, int> _actualJobDepartments;
        private Dictionary<int, string> _statusNames;
        private Dictionary<int, string> _qualificationNames;

        public FrmEmployeeEdit(int? employeeId)
        {
            _employeeId = employeeId;
            Theme.Apply(this);
            Text = employeeId == null ? "إضافة موظف جديد" : "تعديل بيانات موظف";
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterParent;
            // Small screens: the form scrolls instead of pushing the save buttons
            // out of view, and the initial height is clamped to the working area.
            AutoScroll = true;
            int workingHeight = Screen.PrimaryScreen.WorkingArea.Height;
            ClientSize = new Size(760, Math.Min(760, workingHeight - 90));
            Theme.ApplyMinimumSize(this);
            MinimumSize = new Size(800, 540);

            BuildControls();
            LoadLookups();
            if (employeeId != null)
            {
                LoadEmployee(employeeId.Value);
            }
        }

        // ---------------- control construction ----------------

        private static Label FieldLabel(string caption)
        {
            Label label = new Label();
            label.Text = caption;
            label.AutoSize = false;
            label.Size = new Size(140, 22);
            label.Margin = new Padding(3, 8, 3, 0);
            Theme.StyleFieldLabel(label);
            return label;
        }

        private static TextBox FieldBox()
        {
            TextBox box = new TextBox();
            box.Margin = new Padding(3, 4, 3, 0);
            box.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            Theme.StyleInput(box);
            return box;
        }

        private static ComboBox FieldCombo()
        {
            ComboBox combo = new ComboBox();
            combo.Margin = new Padding(3, 4, 3, 0);
            combo.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            Theme.StyleInput(combo);
            return combo;
        }

        private static DateTimePicker FieldDate(bool showCheckBox)
        {
            DateTimePicker picker = new DateTimePicker();
            picker.Margin = new Padding(3, 4, 3, 0);
            picker.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            picker.Format = DateTimePickerFormat.Short;
            picker.ShowCheckBox = showCheckBox;
            return picker;
        }

        private void BuildControls()
        {
            // phase 08 layout: the absolute two-column coordinate grid is
            // replaced by a four-column table (label 140 / field 200, twice)
            // with explicit row heights mirroring the old 35px rhythm. In the
            // mirrored dialog column zero renders at the right edge, exactly
            // like the old labelX/col2LabelX coordinates. The table is sized
            // (not docked) so AutoScroll still scrolls it on small windows.
            // Lookup binding, cascading, validation and the save contract
            // below are untouched.
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.AutoSize = true;
            grid.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            grid.ColumnCount = 4;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            grid.RowCount = 15;
            for (int i = 0; i < 13; i++)
            {
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            }
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));  // notes row
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 152)); // photo row
            grid.Padding = new Padding(20, 20, 20, 12);

            // column one (rows 0..12), top to bottom exactly as before
            _txtCode = FieldBox();
            _txtCode.RightToLeft = RightToLeft.No;
            _txtCode.MaxLength = 20;
            grid.Controls.Add(FieldLabel("كود الموظف *:"), 0, 0);
            grid.Controls.Add(_txtCode, 1, 0);

            _txtNationalId = FieldBox();
            _txtNationalId.RightToLeft = RightToLeft.No;
            _txtNationalId.MaxLength = 20;
            grid.Controls.Add(FieldLabel("الرقم القومي:"), 0, 1);
            grid.Controls.Add(_txtNationalId, 1, 1);

            _txtNameAr = FieldBox();
            grid.Controls.Add(FieldLabel("الاسم بالعربية *:"), 0, 2);
            grid.Controls.Add(_txtNameAr, 1, 2);

            _txtNameEn = FieldBox();
            _txtNameEn.RightToLeft = RightToLeft.No;
            grid.Controls.Add(FieldLabel("الاسم بالإنجليزية:"), 0, 3);
            grid.Controls.Add(_txtNameEn, 1, 3);

            _cboGender = FieldCombo();
            foreach (string gender in GenderLabels)
            {
                _cboGender.Items.Add(gender);
            }
            grid.Controls.Add(FieldLabel("النوع:"), 0, 4);
            grid.Controls.Add(_cboGender, 1, 4);

            _dtpBirthDate = FieldDate(true);
            grid.Controls.Add(FieldLabel("تاريخ الميلاد:"), 0, 5);
            grid.Controls.Add(_dtpBirthDate, 1, 5);

            _dtpHireDate = FieldDate(false);
            _dtpHireDate.Value = DateTime.Today;
            grid.Controls.Add(FieldLabel("تاريخ التعيين *:"), 0, 6);
            grid.Controls.Add(_dtpHireDate, 1, 6);

            _cboCompany = FieldCombo();
            _cboCompany.SelectedIndexChanged += HandleCompanyChanged;
            grid.Controls.Add(FieldLabel("الشركة *:"), 0, 7);
            grid.Controls.Add(_cboCompany, 1, 7);

            _cboBranch = FieldCombo();
            grid.Controls.Add(FieldLabel("الفرع:"), 0, 8);
            grid.Controls.Add(_cboBranch, 1, 8);

            _cboDepartment = FieldCombo();
            _cboDepartment.SelectedIndexChanged += HandleDepartmentChanged;
            grid.Controls.Add(FieldLabel("القسم *:"), 0, 9);
            grid.Controls.Add(_cboDepartment, 1, 9);

            _cboSection = FieldCombo();
            grid.Controls.Add(FieldLabel("القطاع:"), 0, 10);
            grid.Controls.Add(_cboSection, 1, 10);

            _cboJobTitle = FieldCombo();
            grid.Controls.Add(FieldLabel("المسمى الوظيفي *:"), 0, 11);
            grid.Controls.Add(_cboJobTitle, 1, 11);

            _cboActualJob = FieldCombo();
            grid.Controls.Add(FieldLabel("الوظيفة الفعلية:"), 0, 12);
            grid.Controls.Add(_cboActualJob, 1, 12);

            // column two (rows 0..12), same pairing as the old col2LabelX rows
            _cboStatus = FieldCombo();
            grid.Controls.Add(FieldLabel("حالة الموظف *:"), 2, 0);
            grid.Controls.Add(_cboStatus, 3, 0);

            _cboQualification = FieldCombo();
            grid.Controls.Add(FieldLabel("المؤهل:"), 2, 1);
            grid.Controls.Add(_cboQualification, 3, 1);

            _cboEmploymentType = FieldCombo();
            foreach (string label in EmploymentTypeLabels)
            {
                _cboEmploymentType.Items.Add(label);
            }
            _cboEmploymentType.SelectedIndex = 0;
            grid.Controls.Add(FieldLabel("نوع التعيين:"), 2, 2);
            grid.Controls.Add(_cboEmploymentType, 3, 2);

            _txtPhone = FieldBox();
            _txtPhone.RightToLeft = RightToLeft.No;
            grid.Controls.Add(FieldLabel("الهاتف:"), 2, 3);
            grid.Controls.Add(_txtPhone, 3, 3);

            _txtEmail = FieldBox();
            _txtEmail.RightToLeft = RightToLeft.No;
            grid.Controls.Add(FieldLabel("البريد الإلكتروني:"), 2, 4);
            grid.Controls.Add(_txtEmail, 3, 4);

            _txtAddress = FieldBox();
            grid.Controls.Add(FieldLabel("العنوان:"), 2, 5);
            grid.Controls.Add(_txtAddress, 3, 5);

            _txtEnroll = FieldBox();
            _txtEnroll.RightToLeft = RightToLeft.No;
            grid.Controls.Add(FieldLabel("رقم البصمة:"), 2, 6);
            grid.Controls.Add(_txtEnroll, 3, 6);

            _txtShiftGroup = FieldBox();
            _txtShiftGroup.RightToLeft = RightToLeft.No;
            grid.Controls.Add(FieldLabel("مجموعة الورديات:"), 2, 7);
            grid.Controls.Add(_txtShiftGroup, 3, 7);

            _numContractHours = new NumericUpDown();
            _numContractHours.Margin = new Padding(3, 4, 3, 0);
            _numContractHours.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            _numContractHours.Minimum = 1;
            _numContractHours.Maximum = 12;
            _numContractHours.Value = 6;
            _numContractHours.DecimalPlaces = 1;
            grid.Controls.Add(FieldLabel("ساعات العقد *:"), 2, 8);
            grid.Controls.Add(_numContractHours, 3, 8);

            _numSalary = new NumericUpDown();
            _numSalary.Margin = new Padding(3, 4, 3, 0);
            _numSalary.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            _numSalary.Minimum = 0;
            _numSalary.Maximum = 999999;
            _numSalary.DecimalPlaces = 2;
            grid.Controls.Add(FieldLabel("الراتب:"), 2, 9);
            grid.Controls.Add(_numSalary, 3, 9);

            _dtpFirstWork = FieldDate(true);
            grid.Controls.Add(FieldLabel("تاريخ أول استلام عمل:"), 2, 10);
            grid.Controls.Add(_dtpFirstWork, 3, 10);

            _dtpNominalHire = FieldDate(true);
            grid.Controls.Add(FieldLabel("تاريخ التعيين الفرضي:"), 2, 11);
            grid.Controls.Add(_dtpNominalHire, 3, 11);

            _dtpJobKeep = FieldDate(true);
            grid.Controls.Add(FieldLabel("تاريخ حفظ الوظيفة:"), 2, 12);
            grid.Controls.Add(_dtpJobKeep, 3, 12);

            _txtNotes = new TextBox();
            Theme.StyleInput(_txtNotes);
            _txtNotes.Multiline = true;
            _txtNotes.Height = 50;
            _txtNotes.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            grid.Controls.Add(FieldLabel("ملاحظات:"), 0, 13);
            grid.Controls.Add(_txtNotes, 1, 13);
            grid.SetColumnSpan(_txtNotes, 3);

            // employee photo: preview + pick + clear (stored as relative app path)
            _photoBox = new PictureBox();
            _photoBox.Size = new Size(110, 140);
            _photoBox.Margin = new Padding(0, 4, 0, 0);
            _photoBox.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            _photoBox.BorderStyle = BorderStyle.FixedSingle;
            _photoBox.SizeMode = PictureBoxSizeMode.Zoom;
            _photoBox.BackColor = Theme.PhotoPlaceholderBack;
            grid.Controls.Add(FieldLabel("صورة الموظف:"), 0, 14);
            grid.Controls.Add(_photoBox, 1, 14);

            Button btnPickPhoto = new Button();
            btnPickPhoto.Text = "اختيار صورة…";
            btnPickPhoto.Size = new Size(120, 30);
            btnPickPhoto.Click += OnPickPhotoClick;
            Theme.StyleSecondaryButton(btnPickPhoto);

            Button btnClearPhoto = new Button();
            btnClearPhoto.Text = "إزالة الصورة";
            btnClearPhoto.Size = new Size(120, 30);
            btnClearPhoto.Click += delegate { SetPhoto(null); };
            Theme.StyleSecondaryButton(btnClearPhoto);

            FlowLayoutPanel photoButtons = new FlowLayoutPanel();
            // the old buttons were stacked vertically at one x; TopDown flow
            // (reversed horizontally by the inherited RTL) keeps that order.
            photoButtons.FlowDirection = FlowDirection.TopDown;
            photoButtons.WrapContents = false;
            photoButtons.AutoSize = true;
            photoButtons.Margin = new Padding(0, 8, 0, 0);
            photoButtons.Controls.Add(btnPickPhoto);
            photoButtons.Controls.Add(btnClearPhoto);
            grid.Controls.Add(photoButtons, 2, 14);
            grid.SetColumnSpan(photoButtons, 2);

            Controls.Add(grid);

            // persistent bottom bar: the save/cancel buttons can never scroll
            // away, working at every window size (mirrored RTL: same order as
            // the other dialogs — cancel logically left, save logically right).
            Panel buttonBar = new Panel();
            buttonBar.Dock = DockStyle.Bottom;
            buttonBar.Height = 48;
            buttonBar.BackColor = Theme.ToolbarColor;

            Button btnSave = new Button();
            btnSave.Text = "حفظ";
            btnSave.Size = new Size(120, 32);
            btnSave.Location = new Point(20, 8);
            btnSave.Click += OnSaveClick;
            Theme.StylePrimaryButton(btnSave);
            buttonBar.Controls.Add(btnSave);

            Button btnCancel = new Button();
            btnCancel.Text = "إلغاء";
            btnCancel.Size = new Size(120, 32);
            btnCancel.Location = new Point(620, 8);
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            Theme.StyleSecondaryButton(btnCancel);
            buttonBar.Controls.Add(btnCancel);

            // pin the cancel button to the (logical) right side at every width —
            // the bar is mirrored RTL, so this keeps cancel visually at the end.
            EventHandler repositionButtons = delegate
            {
                btnCancel.Left = buttonBar.ClientSize.Width - 140;
                btnSave.Left = 20;
            };
            buttonBar.Resize += repositionButtons;

            Controls.Add(buttonBar);
            repositionButtons(null, EventArgs.Empty);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
            btnSave.TabIndex = 99;
            btnCancel.TabIndex = 100;
        }

        // ---------------- lookup loading and combo binding ----------------

        private void LoadLookups()
        {
            List<Company> companies = OrganizationBLL.Companies(false);
            List<Branch> branches = OrganizationBLL.Branches(false);
            List<Department> departments = OrganizationBLL.Departments(false);
            List<Section> sections = OrganizationBLL.Sections(null, false);
            List<JobTitle> jobTitles = OrganizationBLL.JobTitles(false);
            List<ActualJob> actualJobs = OrganizationBLL.ActualJobs(null, false);
            List<EmployeeStatus> statuses = OrganizationBLL.EmployeeStatuses();
            List<Qualification> qualifications = OrganizationBLL.Qualifications();

            _companyNames = BuildNames(companies,
                delegate(Company c) { return c.CompanyId; },
                delegate(Company c) { return Display(c.IsActive, c.CompanyNameAr); });
            _branchNames = BuildNames(branches,
                delegate(Branch b) { return b.BranchId; },
                delegate(Branch b) { return Display(b.IsActive, b.BranchName); });
            _branchCompanies = BuildParents(branches,
                delegate(Branch b) { return b.BranchId; },
                delegate(Branch b) { return b.CompanyId; });
            _departmentNames = BuildNames(departments,
                delegate(Department d) { return d.DepartmentId; },
                delegate(Department d) { return Display(d.IsActive, d.DepartmentName); });
            _sectionNames = BuildNames(sections,
                delegate(Section s) { return s.SectionId; },
                delegate(Section s) { return Display(s.IsActive, s.SectionName); });
            _sectionDepartments = BuildParents(sections,
                delegate(Section s) { return s.SectionId; },
                delegate(Section s) { return s.DepartmentId; });
            _jobTitleNames = BuildNames(jobTitles,
                delegate(JobTitle j) { return j.JobTitleId; },
                delegate(JobTitle j) { return Display(j.IsActive, j.TitleName); });
            _actualJobNames = BuildNames(actualJobs,
                delegate(ActualJob a) { return a.ActualJobId; },
                delegate(ActualJob a) { return Display(a.IsActive, a.JobName); });
            _actualJobDepartments = BuildParents(actualJobs,
                delegate(ActualJob a) { return a.ActualJobId; },
                delegate(ActualJob a) { return a.DepartmentId; });
            _statusNames = BuildNames(statuses,
                delegate(EmployeeStatus s) { return s.EmployeeStatusId; },
                delegate(EmployeeStatus s) { return s.StatusName; });
            _qualificationNames = BuildNames(qualifications,
                delegate(Qualification q) { return q.QualificationId; },
                delegate(Qualification q) { return q.QualName; });

            BindCombo(_cboCompany, _companyNames, true);
            BindCombo(_cboDepartment, _departmentNames, true);
            BindCombo(_cboJobTitle, _jobTitleNames, true);
            BindCombo(_cboStatus, _statusNames, true);
            BindCombo(_cboQualification, OptionalDictionary(_qualificationNames), false);

            FillBranches();
            FillSections();
            FillActualJobs();
        }

        /// <summary>Marks inactive rows with a (معطل) suffix so old references stay visible.</summary>
        private static string Display(bool? isActive, string name)
        {
            if (isActive == false)
            {
                return name + " (معطل)";
            }
            return name;
        }

        private static Dictionary<int, string> BuildNames<T>(List<T> source, Converter<T, int> getId, Converter<T, string> getName) where T : class
        {
            Dictionary<int, string> names = new Dictionary<int, string>();
            foreach (T item in source)
            {
                names[getId(item)] = getName(item);
            }
            return names;
        }

        private static Dictionary<int, int> BuildParents<T>(List<T> source, Converter<T, int> getId, Converter<T, int?> getParentId) where T : class
        {
            Dictionary<int, int> parents = new Dictionary<int, int>();
            foreach (T item in source)
            {
                int? parentId = getParentId(item);
                if (parentId != null)
                {
                    parents[getId(item)] = parentId.Value;
                }
            }
            return parents;
        }

        /// <summary>Wraps values into an optional dictionary with the (بدون) sentinel at Id 0.</summary>
        private static Dictionary<int, string> OptionalDictionary(Dictionary<int, string> source)
        {
            Dictionary<int, string> options = new Dictionary<int, string>();
            options[0] = OptionNone;
            foreach (KeyValuePair<int, string> pair in source)
            {
                options.Add(pair.Key, pair.Value);
            }
            return options;
        }

        /// <summary>
        /// Binds (Id, Name) pairs so the selected Id always travels with the item
        /// through ValueMember = "Key". No index arithmetic, no name matching.
        /// When requireSelection is true the combo starts unselected (-1) so the
        /// user must pick a value explicitly; the sentinel is then absent by design.
        /// </summary>
        private static void BindCombo(ComboBox combo, Dictionary<int, string> options, bool requireSelection)
        {
            if (options == null || options.Count == 0)
            {
                combo.DataSource = null;
                combo.SelectedIndex = -1;
                return;
            }
            if (!requireSelection && !StartsWithSentinel(options))
            {
                options = OptionalDictionary(options);
            }
            Theme.BindDictionary(combo, options);
            if (requireSelection)
            {
                combo.SelectedIndex = -1;
            }
        }

        /// <summary>Single-argument form: binds the combo as an optional (sentinel-first) list.</summary>
        private static void BindCombo(ComboBox combo, Dictionary<int, string> options)
        {
            BindCombo(combo, options, false);
        }

        /// <summary>Checks whether the first entry is the Id-0 sentinel.</summary>
        private static bool StartsWithSentinel(Dictionary<int, string> options)
        {
            foreach (KeyValuePair<int, string> pair in options)
            {
                return pair.Key == 0;
            }
            return false;
        }

        /// <summary>Reads the real Id of the selected item; null for the sentinel or empty selection.</summary>
        private static int? SelectedId(ComboBox combo)
        {
            if (combo.SelectedIndex < 0)
            {
                return null;
            }
            object value = combo.SelectedValue;
            if (value == null)
            {
                return null;
            }
            int id = Convert.ToInt32(value);
            if (id == 0)
            {
                return null;
            }
            return id;
        }

        /// <summary>Reads a mandatory Id; throws an Arabic BusinessException when nothing is selected.</summary>
        private static int RequiredId(ComboBox combo, string caption)
        {
            int? id = SelectedId(combo);
            if (id == null)
            {
                throw new BusinessException("الرجاء اختيار: " + caption);
            }
            return id.Value;
        }

        /// <summary>Selects the row whose Id matches; Id 0 selects the sentinel, null clears the selection.</summary>
        private static void SetComboValue(ComboBox combo, int? id)
        {
            combo.SelectedValue = id == null ? 0 : id.Value;
        }

        // ---------------- cascading fills ----------------

        private void HandleCompanyChanged(object sender, EventArgs args)
        {
            FillBranches();
        }

        private void HandleDepartmentChanged(object sender, EventArgs args)
        {
            FillSections();
            FillActualJobs();
        }

        /// <summary>Fills the branch options limited to the selected company.</summary>
        private void FillBranches()
        {
            if (_branchNames == null)
            {
                return;
            }
            int? companyId = SelectedId(_cboCompany);
            Dictionary<int, string> options = new Dictionary<int, string>();
            options[0] = OptionNone;
            if (companyId != null)
            {
                foreach (KeyValuePair<int, string> pair in _branchNames)
                {
                    int parent;
                    if (_branchCompanies.TryGetValue(pair.Key, out parent) && parent == companyId.Value)
                    {
                        options.Add(pair.Key, pair.Value);
                    }
                }
            }
            BindCombo(_cboBranch, options);
        }

        /// <summary>Fills the section options limited to the selected department.</summary>
        private void FillSections()
        {
            if (_sectionNames == null)
            {
                return;
            }
            int? departmentId = SelectedId(_cboDepartment);
            Dictionary<int, string> options = new Dictionary<int, string>();
            options[0] = OptionNone;
            if (departmentId != null)
            {
                foreach (KeyValuePair<int, string> pair in _sectionNames)
                {
                    int parent;
                    if (_sectionDepartments.TryGetValue(pair.Key, out parent) && parent == departmentId.Value)
                    {
                        options.Add(pair.Key, pair.Value);
                    }
                }
            }
            BindCombo(_cboSection, options);
        }

        /// <summary>Fills the actual job options limited to the selected department.</summary>
        private void FillActualJobs()
        {
            if (_actualJobNames == null)
            {
                return;
            }
            int? departmentId = SelectedId(_cboDepartment);
            Dictionary<int, string> options = new Dictionary<int, string>();
            options[0] = OptionNone;
            if (departmentId != null)
            {
                foreach (KeyValuePair<int, string> pair in _actualJobNames)
                {
                    int parent;
                    if (_actualJobDepartments.TryGetValue(pair.Key, out parent) && parent == departmentId.Value)
                    {
                        options.Add(pair.Key, pair.Value);
                    }
                }
            }
            BindCombo(_cboActualJob, options);
        }

        // ---------------- data loading ----------------

        private void LoadEmployee(int employeeId)
        {
            Employee employee = EmployeeBLL.GetById(employeeId);
            if (employee == null)
            {
                Theme.ShowError("الموظف غير موجود.");
                Close();
                return;
            }
            _txtCode.Text = employee.EmployeeCode ?? string.Empty;
            _txtCode.Enabled = false;
            _txtNationalId.Text = employee.NationalId ?? string.Empty;
            _txtNameAr.Text = employee.FullNameAr ?? string.Empty;
            _txtNameEn.Text = employee.FullNameEn ?? string.Empty;
            for (int index = 0; index < GenderLabels.Length; index++)
            {
                if (string.Equals(employee.Gender, GenderLabels[index], StringComparison.Ordinal))
                {
                    _cboGender.SelectedIndex = index;
                    break;
                }
            }
            if (employee.BirthDate != null)
            {
                _dtpBirthDate.Checked = true;
                _dtpBirthDate.Value = employee.BirthDate.Value;
            }
            if (employee.HireDate != null)
            {
                _dtpHireDate.Value = employee.HireDate.Value;
            }
            SetComboValue(_cboCompany, employee.CompanyId);
            SetComboValue(_cboBranch, employee.BranchId);
            SetComboValue(_cboDepartment, employee.DepartmentId);
            SetComboValue(_cboSection, employee.SectionId);
            SetComboValue(_cboJobTitle, employee.JobTitleId);
            SetComboValue(_cboActualJob, employee.ActualJobId);
            SetComboValue(_cboStatus, employee.EmployeeStatusId);
            SetComboValue(_cboQualification, employee.QualificationId);
            if (!string.IsNullOrEmpty(employee.EmploymentType))
            {
                for (int index = 0; index < EmploymentTypeValues.Length; index++)
                {
                    if (string.Equals(employee.EmploymentType, EmploymentTypeValues[index], StringComparison.Ordinal))
                    {
                        _cboEmploymentType.SelectedIndex = index;
                        break;
                    }
                }
            }
            _txtPhone.Text = employee.Phone ?? string.Empty;
            _txtEmail.Text = employee.Email ?? string.Empty;
            _txtAddress.Text = employee.Address ?? string.Empty;
            _txtEnroll.Text = employee.DeviceEnrollNumber ?? string.Empty;
            _txtShiftGroup.Text = employee.ShiftGroupCode ?? string.Empty;
            if (employee.ContractHours != null)
            {
                _numContractHours.Value = Convert.ToDecimal(employee.ContractHours.Value);
            }
            if (employee.Salary != null)
            {
                _numSalary.Value = employee.Salary.Value;
            }
            _txtNotes.Text = employee.Notes ?? string.Empty;
            if (employee.FirstWorkDate != null)
            {
                _dtpFirstWork.Checked = true;
                _dtpFirstWork.Value = employee.FirstWorkDate.Value;
            }
            if (employee.NominalHireDate != null)
            {
                _dtpNominalHire.Checked = true;
                _dtpNominalHire.Value = employee.NominalHireDate.Value;
            }
            if (employee.JobKeepDate != null)
            {
                _dtpJobKeep.Checked = true;
                _dtpJobKeep.Value = employee.JobKeepDate.Value;
            }
            SetPhoto(employee.PhotoPath); // show the stored photo when editing an existing employee
        }

        // ---------------- save ----------------

        private void OnSaveClick(object sender, EventArgs args)
        {
            try
            {
                Employee employee;
                if (_employeeId != null)
                {
                    employee = EmployeeBLL.GetById(_employeeId.Value);
                }
                else
                {
                    employee = new Employee();
                    employee.EmployeeCode = _txtCode.Text;
                }
                if (employee == null)
                {
                    Theme.ShowError("الموظف غير موجود أو مؤرشف، لا يمكن تعديله.");
                    return;
                }
                employee.NationalId = EmptyToNull(_txtNationalId.Text);
                employee.FullNameAr = EmptyToNull(_txtNameAr.Text);
                employee.FullNameEn = EmptyToNull(_txtNameEn.Text);
                employee.Gender = Convert.ToString(_cboGender.SelectedItem);
                employee.BirthDate = _dtpBirthDate.Checked ? (DateTime?)_dtpBirthDate.Value.Date : null;
                employee.HireDate = _dtpHireDate.Value.Date;
                employee.CompanyId = RequiredId(_cboCompany, "الشركة");
                employee.BranchId = SelectedId(_cboBranch);
                employee.DepartmentId = RequiredId(_cboDepartment, "القسم");
                employee.SectionId = SelectedId(_cboSection);
                employee.JobTitleId = RequiredId(_cboJobTitle, "المسمى الوظيفي");
                employee.ActualJobId = SelectedId(_cboActualJob);
                employee.EmployeeStatusId = RequiredId(_cboStatus, "حالة الموظف");
                employee.QualificationId = SelectedId(_cboQualification);
                employee.EmploymentType = EmploymentTypeToken();
                employee.Phone = EmptyToNull(_txtPhone.Text);
                employee.Email = EmptyToNull(_txtEmail.Text);
                employee.Address = EmptyToNull(_txtAddress.Text);
                employee.DeviceEnrollNumber = EmptyToNull(_txtEnroll.Text);
                employee.ShiftGroupCode = string.IsNullOrWhiteSpace(_txtShiftGroup.Text) ? "G1" : _txtShiftGroup.Text.Trim();
                employee.ContractHours = (float)_numContractHours.Value;
                employee.Salary = _numSalary.Value == 0 ? (decimal?)null : _numSalary.Value;
                employee.Notes = EmptyToNull(_txtNotes.Text);
                employee.PhotoPath = _photoPath;
                employee.FirstWorkDate = _dtpFirstWork.Checked ? (DateTime?)_dtpFirstWork.Value.Date : null;
                employee.NominalHireDate = _dtpNominalHire.Checked ? (DateTime?)_dtpNominalHire.Value.Date : null;
                employee.JobKeepDate = _dtpJobKeep.Checked ? (DateTime?)_dtpJobKeep.Value.Date : null;

                if (_employeeId == null)
                {
                    EmployeeBLL.Add(employee);
                    Theme.ShowInfo("تم إضافة الموظف بنجاح.");
                }
                else
                {
                    EmployeeBLL.Update(employee);
                    Theme.ShowInfo("تم حفظ التعديلات بنجاح.");
                }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmEmployeeEdit.OnSaveClick");
                Theme.ShowError("حدث خطأ أثناء الحفظ. تم حفظ التفاصيل في السجلات.");
            }
        }

        // ---------------- employee photo ----------------

        private void OnPickPhotoClick(object sender, EventArgs args)
        {
            try
            {
                using (OpenFileDialog dialog = new OpenFileDialog())
                {
                    dialog.Title = "اختيار صورة الموظف";
                    dialog.Filter = "صور|*.jpg;*.jpeg;*.png;*.bmp";
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                    string legacyPhotos = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Photos");
                    string folder = System.IO.Directory.Exists(legacyPhotos)
                        ? legacyPhotos
                        : System.IO.Path.Combine(HR.Helpers.AppContext.DataFolder, "Photos");
                    if (!System.IO.Directory.Exists(folder))
                    {
                        System.IO.Directory.CreateDirectory(folder);
                    }
                    string safeName = (_employeeId != null ? _employeeId.Value.ToString() : "new") + "_" +
                        DateTime.Now.ToString("yyyyMMddHHmmss") + System.IO.Path.GetExtension(dialog.FileName);
                    System.IO.File.Copy(dialog.FileName, System.IO.Path.Combine(folder, safeName), true);
                    SetPhoto(System.IO.Path.Combine("Photos", safeName));
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmEmployeeEdit.OnPickPhotoClick");
                Theme.ShowError("تعذر نسخ الصورة. تأكد من أن الملف صورة صالحة.");
            }
        }

        private void SetPhoto(string storedPath)
        {
            _photoPath = storedPath;
            if (_photoBox.Image != null)
            {
                Image old = _photoBox.Image;
                _photoBox.Image = null;
                old.Dispose();
            }
            if (string.IsNullOrEmpty(storedPath))
            {
                return;
            }
            try
            {
                string resolved = System.IO.Path.IsPathRooted(storedPath) ? storedPath :
                    ResolveStoredPhoto(storedPath);
                if (System.IO.File.Exists(resolved))
                {
                    // GDI+ keeps using the stream for the image lifetime: read the bytes
                    // and hand the image a private MemoryStream that is never disposed.
                    byte[] imageBytes = System.IO.File.ReadAllBytes(resolved);
                    System.IO.MemoryStream memory = new System.IO.MemoryStream(imageBytes);
                    _photoBox.Image = Image.FromStream(memory);
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmEmployeeEdit.SetPhoto");
            }
        }

        /// <summary>Resolves a stored relative photo path against the data folder first,
        /// then the legacy program folder, so pre-2.3.12 photos keep loading.</summary>
        private static string ResolveStoredPhoto(string storedPath)
        {
            string dataRelative = System.IO.Path.Combine(HR.Helpers.AppContext.DataFolder, storedPath);
            if (System.IO.File.Exists(dataRelative))
            {
                return dataRelative;
            }
            return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, storedPath);
        }

        /// <summary>Maps the selected Arabic label of employment type to its stored token.</summary>
        private string EmploymentTypeToken()
        {
            int index = _cboEmploymentType.SelectedIndex;
            if (index < 0)
            {
                return null;
            }
            return EmploymentTypeValues[index];
        }

        private static string EmptyToNull(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }
            return text.Trim();
        }
    }
}
