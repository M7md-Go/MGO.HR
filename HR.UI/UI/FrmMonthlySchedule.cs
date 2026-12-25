using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.UI.UI
{
    /// <summary>
    /// Monthly schedule screen (rule 7): employees in rows, days of the month in
    /// columns, each cell a shift-combo. Copy row/day/week + previous month,
    /// automatic fill, undo against an in-memory snapshot, save through
    /// ScheduleBLL (which runs every rule-8 validation and audit), and month
    /// lock/unlock with a mandatory reason. All SQL lives in ScheduleDAL —
    /// nothing here touches the database directly.
    /// </summary>
    public partial class FrmMonthlySchedule : Form
    {
        private NumericUpDown _numYear;
        private ComboBox _cboMonth;
        private ComboBox _cboDepartment;
        private ComboBox _cboSection;
        private ComboBox _cboDefaultShift;
        private Button _btnLoad;
        private Button _btnSave;
        private Button _btnFill;
        private Button _btnCopyRow;
        private Button _btnPasteRow;
        private Button _btnCopyDay;
        private Button _btnPasteDay;
        private Button _btnCopyWeek;
        private Button _btnPasteWeek;
        private Button _btnCopyPrevMonth;
        private Button _btnUndo;
        private Button _btnLock;
        private Button _btnUnlock;
        private Label _lblState;
        private DataGridView _grid;
        private ComboBox _cboTemplate;
        private Button _btnRotate;
        private Button _btnCoverage;
        private Button _btnSubmit;
        private Button _btnApprove;
        private Button _btnReject;
        private Button _btnPrint;
        private Label _lblApproval;
        private Label _lblCount;
        private Label _lblEmpty;

        private MonthData _data;
        private List<DayOfWeek> _restDays;
        private Dictionary<int, Dictionary<int, int>> _cells;
        private Dictionary<int, Dictionary<int, int>> _snapshot;
        private Dictionary<int, int> _rowClipboard;
        private Dictionary<int, int> _dayClipboard;
        private Dictionary<int, int> _weekClipboard;
        private Dictionary<int, string> _departmentNames;
        private Dictionary<int, string> _sectionNames;
        private bool _loadingGrid;
        private HashSet<int> _holidayDays;
        private bool _loadingMonth;

        public FrmMonthlySchedule()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied — RTL flow comes from the containers
            Text = "الجدول الشهري";
            ClientSize = new Size(1240, 660);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "الجدول الشهري للورديات";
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
            // FlowLayoutPanel: RTL=Yes (inherited from the form) already reverses the flow;
            // an explicit RightToLeft cancelled that reversal and rendered the bar left-to-right.
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = true;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            _numYear = new NumericUpDown();
            _numYear.Minimum = 2000;
            _numYear.Maximum = 2100;
            _numYear.Value = DateTime.Today.Year;
            _numYear.Width = 72;
            _numYear.TextAlign = HorizontalAlignment.Center;

            _cboMonth = new ComboBox();
            _cboMonth.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboMonth.Width = 110;
            for (int month = 1; month <= 12; month++)
            {
                _cboMonth.Items.Add(month + " - " + ArabicDates.MonthName(month));
            }
            _cboMonth.SelectedIndex = DateTime.Today.Month - 1;

            _cboDepartment = new ComboBox();
            _cboDepartment.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboDepartment.Width = 150;
            _cboDepartment.SelectedIndexChanged += delegate { FillSections(); };

            _cboSection = new ComboBox();
            _cboSection.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboSection.Width = 150;

            _cboDefaultShift = new ComboBox();
            _cboDefaultShift.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboDefaultShift.Width = 120;

            _btnLoad = new Button();
            _btnLoad.Text = "تحميل";
            _btnLoad.Click += delegate { OnLoadClick(); };
            Theme.StyleSecondaryButton(_btnLoad);

            _btnSave = new Button();
            _btnSave.Text = "حفظ";
            _btnSave.Click += delegate { OnSaveClick(); };
            Theme.StyleSecondaryButton(_btnSave);

            _btnFill = new Button();
            _btnFill.Text = "ملء تلقائي";
            _btnFill.Click += delegate { OnFillClick(); };
            Theme.StyleSecondaryButton(_btnFill);

            _btnCopyRow = new Button();
            _btnCopyRow.Text = "نسخ صف";
            _btnCopyRow.Click += delegate { OnCopyRowClick(); };
            Theme.StyleSecondaryButton(_btnCopyRow);

            _btnPasteRow = new Button();
            _btnPasteRow.Text = "لصق صف";
            _btnPasteRow.Click += delegate { OnPasteRowClick(); };
            Theme.StyleSecondaryButton(_btnPasteRow);

            _btnCopyDay = new Button();
            _btnCopyDay.Text = "نسخ يوم";
            _btnCopyDay.Click += delegate { OnCopyDayClick(); };
            Theme.StyleSecondaryButton(_btnCopyDay);

            _btnPasteDay = new Button();
            _btnPasteDay.Text = "لصق يوم";
            _btnPasteDay.Click += delegate { OnPasteDayClick(); };
            Theme.StyleSecondaryButton(_btnPasteDay);

            _btnCopyWeek = new Button();
            _btnCopyWeek.Text = "نسخ أسبوع";
            _btnCopyWeek.Click += delegate { OnCopyWeekClick(); };
            Theme.StyleSecondaryButton(_btnCopyWeek);

            _btnPasteWeek = new Button();
            _btnPasteWeek.Text = "لصق أسبوع";
            _btnPasteWeek.Click += delegate { OnPasteWeekClick(); };
            Theme.StyleSecondaryButton(_btnPasteWeek);

            _btnCopyPrevMonth = new Button();
            _btnCopyPrevMonth.Text = "نسخ الشهر السابق";
            _btnCopyPrevMonth.Click += delegate { OnCopyPrevMonthClick(); };
            Theme.StyleSecondaryButton(_btnCopyPrevMonth);

            _btnUndo = new Button();
            _btnUndo.Text = "تراجع";
            _btnUndo.Click += delegate { OnUndoClick(); };
            Theme.StyleSecondaryButton(_btnUndo);

            _btnLock = new Button();
            _btnLock.Text = "قفل الشهر";
            _btnLock.Click += delegate { OnLockClick(); };
            Theme.StyleSecondaryButton(_btnLock);

            _btnUnlock = new Button();
            _btnUnlock.Text = "فتح الشهر";
            _btnUnlock.Click += delegate { OnUnlockClick(); };
            Theme.StyleSecondaryButton(_btnUnlock);

            _cboTemplate = new ComboBox();
            _cboTemplate.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboTemplate.Width = 150;
            foreach (string templateName in ScheduleBLL.RotationTemplateNames())
            {
                _cboTemplate.Items.Add(templateName);
            }
            if (_cboTemplate.Items.Count > 0)
            {
                _cboTemplate.SelectedIndex = 0;
            }

            _btnRotate = new Button();
            _btnRotate.Text = "تطبيق نمط دوري";
            _btnRotate.Click += delegate { OnRotateClick(); };
            Theme.StyleSecondaryButton(_btnRotate);

            _btnCoverage = new Button();
            _btnCoverage.Text = "خريطة التغطية";
            _btnCoverage.Click += delegate { OnCoverageClick(); };
            Theme.StyleSecondaryButton(_btnCoverage);


            _btnSubmit = new Button();
            _btnSubmit.Text = "إرسال للاعتماد";
            _btnSubmit.Click += delegate { OnSubmitClick(); };
            Theme.StyleSecondaryButton(_btnSubmit);

            _btnApprove = new Button();
            _btnApprove.Text = "اعتماد نهائي";
            _btnApprove.Click += delegate { OnApproveFinalClick(); };
            Theme.StyleSecondaryButton(_btnApprove);

            _btnReject = new Button();
            _btnReject.Text = "رفض";
            _btnReject.Click += delegate { OnRejectFinalClick(); };
            Theme.StyleSecondaryButton(_btnReject);

            _btnPrint = new Button();
            _btnPrint.Text = "طباعة A3 مع خانات الاعتماد";
            _btnPrint.Click += delegate { OnPrintClick(); };
            Theme.StyleSecondaryButton(_btnPrint);

            _lblApproval = new Label();
            _lblApproval.AutoSize = true;
            _lblApproval.Margin = new Padding(6, 12, 6, 0);

            _lblState = new Label();
            _lblState.AutoSize = true;
            _lblState.Margin = new Padding(6, 12, 6, 0);

            Label lblYear = MakeLabel("السنة:");
            Label lblMonth = MakeLabel("الشهر:");
            Label lblDepartment = MakeLabel("القسم:");
            Label lblSection = MakeLabel("القطاع:");
            Label lblDefault = MakeLabel("وردية الملء:");

            toolbar.Controls.Add(lblYear);
            toolbar.Controls.Add(_numYear);
            toolbar.Controls.Add(lblMonth);
            toolbar.Controls.Add(_cboMonth);
            toolbar.Controls.Add(lblDepartment);
            toolbar.Controls.Add(_cboDepartment);
            toolbar.Controls.Add(lblSection);
            toolbar.Controls.Add(_cboSection);
            toolbar.Controls.Add(_btnLoad);
            toolbar.Controls.Add(_btnSave);
            toolbar.Controls.Add(_btnFill);
            toolbar.Controls.Add(lblDefault);
            toolbar.Controls.Add(_cboDefaultShift);
            toolbar.Controls.Add(_btnCopyRow);
            toolbar.Controls.Add(_btnPasteRow);
            toolbar.Controls.Add(_btnCopyDay);
            toolbar.Controls.Add(_btnPasteDay);
            toolbar.Controls.Add(_btnCopyWeek);
            toolbar.Controls.Add(_btnPasteWeek);
            toolbar.Controls.Add(_btnCopyPrevMonth);
            toolbar.Controls.Add(_btnUndo);
            toolbar.Controls.Add(_btnLock);
            toolbar.Controls.Add(_btnUnlock);
            toolbar.Controls.Add(_cboTemplate);
            toolbar.Controls.Add(_btnRotate);
            toolbar.Controls.Add(_btnCoverage);
            toolbar.Controls.Add(_btnSubmit);
            toolbar.Controls.Add(_btnApprove);
            toolbar.Controls.Add(_btnReject);
            toolbar.Controls.Add(_btnPrint);
            toolbar.Controls.Add(_lblApproval);
            toolbar.Controls.Add(_lblState);

            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = false;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = true;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
            _grid.ColumnHeadersHeight = 44;
            _grid.EditMode = DataGridViewEditMode.EditOnEnter;
            _grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _grid.CurrentCellDirtyStateChanged += delegate
            {
                if (_grid.IsCurrentCellDirty)
                {
                    _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            _grid.CellValueChanged += OnGridCellValueChanged;
            _grid.DataError += delegate(object sender, DataGridViewDataErrorEventArgs e)
            {
                e.ThrowException = false;
            };

            _lblEmpty = ListScreens.CreateEmptyLabel("لا يوجد موظفون نشطون مطابقون للفلاتر المحددة.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            FillDepartments();
            FillSections();
            ApplyPermissionButtons();
        }

        private static Label MakeLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Margin = new Padding(6, 12, 2, 0);
            return label;
        }

        /// <summary>Toolbar buttons gated by permissions (rule 21).</summary>
        private void ApplyPermissionButtons()
        {
            bool canEdit = AppContext.HasPermission("Schedule.Edit");
            bool canApprove = AppContext.HasPermission("Schedule.Approve");
            bool canUnlock = AppContext.HasPermission("Schedule.Unlock");
            _btnSave.Enabled = canEdit;
            _btnFill.Enabled = canEdit;
            _btnCopyRow.Enabled = canEdit;
            _btnPasteRow.Enabled = canEdit;
            _btnCopyDay.Enabled = canEdit;
            _btnPasteDay.Enabled = canEdit;
            _btnCopyWeek.Enabled = canEdit;
            _btnPasteWeek.Enabled = canEdit;
            _btnCopyPrevMonth.Enabled = canEdit;
            _btnUndo.Enabled = canEdit;
            _btnLock.Enabled = canApprove;
            _btnUnlock.Enabled = canUnlock;
            _btnRotate.Enabled = canEdit;
            _btnCoverage.Enabled = true;
            _btnSubmit.Enabled = canEdit;
            _btnApprove.Enabled = canApprove;
            _btnReject.Enabled = canApprove;
            _btnPrint.Enabled = true;
        }

        // ---------------- filters ----------------

        private void FillDepartments()
        {
            _departmentNames = new Dictionary<int, string>();
            Dictionary<int, string> options = new Dictionary<int, string>();
            options[0] = "كل الأقسام";
            foreach (Department department in OrganizationBLL.Departments(true))
            {
                _departmentNames[department.DepartmentId] = department.DepartmentName;
                options[department.DepartmentId] = department.DepartmentName;
            }
            Theme.BindDictionary(_cboDepartment, options);
            _cboDepartment.SelectedValue = 0;
        }

        /// <summary>Sections of the selected department; disabled until a department is chosen.</summary>
        private void FillSections()
        {
            _sectionNames = new Dictionary<int, string>();
            Dictionary<int, string> options = new Dictionary<int, string>();
            options[0] = "كل القطاعات";
            int? departmentId = MatchId(_cboDepartment, _departmentNames);
            if (departmentId != null)
            {
                foreach (Section section in OrganizationBLL.Sections(departmentId, true))
                {
                    _sectionNames[section.SectionId] = section.SectionName;
                    options[section.SectionId] = section.SectionName;
                }
                _cboSection.Enabled = true;
            }
            else
            {
                _cboSection.DataSource = null;
                _cboSection.Items.Clear();
                _cboSection.Items.Add("كل القطاعات");
                _cboSection.SelectedIndex = 0;
                _cboSection.Enabled = false;
                return;
            }
            _cboSection.DataSource = new BindingSource(options, null);
            _cboSection.DisplayMember = "Value";
            _cboSection.ValueMember = "Key";
            _cboSection.SelectedValue = 0;
        }

        /// <summary>Real id behind a sentinel dictionary combo; 0 means (الكل).</summary>
        private static int? MatchId(ComboBox combo, Dictionary<int, string> names)
        {
            object value = combo.SelectedValue;
            if (!(value is int))
            {
                return null;
            }
            int id = (int)value;
            if (id == 0 || names == null || !names.ContainsKey(id))
            {
                return null;
            }
            return id;
        }

        // ---------------- load / bind ----------------

        private void OnLoadClick()
        {
            try
            {
                LoadCurrentMonth();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnLoadClick");
                Theme.ShowError("حدث خطأ أثناء تحميل الجدول الشهري.");
            }
        }

        private void LoadCurrentMonth()
        {
            if (_loadingMonth)
            {
                return;
            }
            int? departmentId = MatchId(_cboDepartment, _departmentNames);
            int? sectionId = departmentId != null ? MatchId(_cboSection, _sectionNames) : null;
            int year = (int)_numYear.Value;
            int month = _cboMonth.SelectedIndex + 1;

            // Phase 2 item 6.8-a: month load off the UI thread (FrmDashboard 6.4
            // pattern) — BLL reads on a worker, apply marshaled back via BeginInvoke.
            _loadingMonth = true;
            _btnLoad.Enabled = false;
            UseWaitCursor = true;
            MonthLoad load = new MonthLoad();
            load.Year = year;
            load.Month = month;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    load.Data = ScheduleBLL.LoadMonth(year, month, departmentId, sectionId);
                    load.RestDaysRaw = SettingsBLL.GetString(WeekRestDays.SettingKey, WeekRestDays.DefaultDays);
                    try
                    {
                        load.HolidayDays = PublicHolidayBLL.HolidayDays(year, month);
                    }
                    catch (Exception holidayError)
                    {
                        load.HolidayError = holidayError;
                        load.HolidayDays = new HashSet<int>();
                    }
                }
                catch (Exception error)
                {
                    load.Error = error;
                }
                if (IsDisposed || !IsHandleCreated)
                {
                    return;
                }
                BeginInvoke(new MethodInvoker(delegate { ApplyMonthData(load); }));
            });
        }

        /// <summary>UI-thread apply for the background month load (6.8-a).</summary>
        private void ApplyMonthData(MonthLoad load)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated)
                {
                    return;
                }
                _loadingMonth = false;
                _btnLoad.Enabled = true;
                UseWaitCursor = false;
                if (load.HolidayError != null)
                {
                    Logger.LogError(load.HolidayError, "FrmMonthlySchedule.LoadMonthData.Holidays");
                }
                if (load.Error != null)
                {
                    BusinessException expected = load.Error as BusinessException;
                    if (expected != null)
                    {
                        Theme.ShowError(expected.Message);
                    }
                    else
                    {
                        Logger.LogError(load.Error, "FrmMonthlySchedule.OnLoadClick");
                        Theme.ShowError("حدث خطأ أثناء تحميل الجدول الشهري.");
                    }
                    return;
                }
                _data = load.Data;
                _restDays = WeekRestDays.Parse(load.RestDaysRaw);
                _holidayDays = load.HolidayDays != null ? load.HolidayDays : new HashSet<int>();
                _cells = Clone(_data.Cells);
                _snapshot = Clone(_cells);
                _rowClipboard = null;
                _dayClipboard = null;
                _weekClipboard = null;
                LoadDefaultShifts();
                BindGrid();
                ListScreens.UpdateCount(_lblCount, _grid.Rows.Count);
                ListScreens.UpdateEmpty(_lblEmpty, _grid, _grid.Rows.Count);
                bool canEdit = !_data.IsLocked || AppContext.IsCurrentUserAdmin;
                _grid.ReadOnly = !canEdit;
                if (_data.IsLocked)
                {
                    _lblState.Text = "الشهر " + load.Year + "-" + load.Month + " مقفل — التعديل لمسؤول النظام فقط (مُسجَّل في سجل العمليات).";
                    _lblState.ForeColor = Theme.StatusBad;
                }
                else
                {
                    _lblState.Text = "مسودة — الشهر " + load.Year + "-" + load.Month + " غير مقفل، التعديل والقفل متاحان حسب الصلاحيات.";
                    _lblState.ForeColor = Theme.StatusOk;
                }
                UpdateApprovalLabel();
            }
            catch (ObjectDisposedException)
            {
                // The form closed while the load was in flight; nothing to update.
            }
        }

        /// <summary>Background month-load result handed to the UI thread (6.8-a).</summary>
        private sealed class MonthLoad
        {
            internal int Year;
            internal int Month;
            internal MonthData Data;
            internal string RestDaysRaw;
            internal HashSet<int> HolidayDays;
            internal Exception HolidayError;
            internal Exception Error;
        }

        /// <summary>Non-rest shifts sorted by code, used as the autofill default.</summary>
        private void LoadDefaultShifts()
        {
            List<Shift> options = new List<Shift>();
            foreach (Shift shift in _data.Shifts.Values)
            {
                if (!CategoryRest(shift))
                {
                    options.Add(shift);
                }
            }
            options.Sort(delegate(Shift a, Shift b)
            {
                return string.Compare(a.ShiftCode, b.ShiftCode, StringComparison.Ordinal);
            });
            _cboDefaultShift.DataSource = options;
            _cboDefaultShift.DisplayMember = "ShiftCode";
            _cboDefaultShift.ValueMember = "ShiftId";
            if (options.Count > 0)
            {
                _cboDefaultShift.SelectedIndex = 0;
            }
            else
            {
                _cboDefaultShift.SelectedIndex = -1;
            }
        }
    }
}
