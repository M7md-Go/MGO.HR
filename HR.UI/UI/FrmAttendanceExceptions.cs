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
    /// Registry of attendance exceptions produced by the engine during a
    /// recalculation (BadShift, Absent, MissingPunch, ...) and added manually by
    /// users. Manual rows survive recalculations and can be deleted here;
    /// engine rows are regenerated and can only be removed by recalculating.
    /// </summary>
    public class FrmAttendanceExceptions : Form
    {
        private static readonly string[] TypeCodes = new string[]
        {
            "", "BadShift", "Absent", "MissingPunch", "ExtraPunch", "Late", "EarlyLeave", "OverContinuous",
            "LateSettlement", "LateAllowanceExceeded", "LeaveWithPunch"
        };

        private ComboBox _cboType;
        private TextBox _txtEmployee;
        private DateTimePicker _dtpFrom;
        private DateTimePicker _dtpTo;
        private ComboBox _cboSection;
        private ComboBox _cboJobTitle;
        private List<Section> _sections;
        private List<JobTitle> _jobTitles;
        private Button _btnDelete;
        private DataGridView _grid;
        private List<AttendanceExceptionView> _rows;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmAttendanceExceptions()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied — RTL flow comes from the containers
            Text = "سجل استثناءات الحضور";
            ClientSize = new Size(1040, 560);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "سجل استثناءات الحضور — المحرك يعيد توليد أسطره عند إعادة الحساب، والأسطر اليدوية تبقى ثابتة";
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

            Label lblType = new Label();
            lblType.Text = "النوع:";
            lblType.AutoSize = true;
            lblType.Margin = new Padding(3, 10, 3, 0);

            _cboType = new ComboBox();
            _cboType.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboType.Width = 130;
            _cboType.Margin = new Padding(3, 8, 3, 0);
            _cboType.Items.Add("كل الأنواع");
            _cboType.Items.Add("وردية غير محددة");
            _cboType.Items.Add("غياب");
            _cboType.Items.Add("بصمة ناقصة");
            _cboType.Items.Add("بصمة زائدة");
            _cboType.Items.Add("تأخير (دقائق)");
            _cboType.Items.Add("انصراف مبكر (دقائق)");
            _cboType.Items.Add("تجاوز ساعات متواصلة");
            _cboType.Items.Add("تأخير يستوجب تسوية (إحالة قانونية)");
            _cboType.Items.Add("تجاوز سقف التأخير الشهري (مجازاة)");
            _cboType.Items.Add("حضور في يوم إجازة معتمدة");
            _cboType.SelectedIndex = 0;

            Label lblEmployee = new Label();
            lblEmployee.Text = "الموظف:";
            lblEmployee.AutoSize = true;
            lblEmployee.Margin = new Padding(3, 10, 3, 0);

            _txtEmployee = new TextBox();
            _txtEmployee.Width = 130;
            _txtEmployee.Margin = new Padding(3, 8, 3, 0);

            _dtpFrom = new DateTimePicker();
            _dtpFrom.Format = DateTimePickerFormat.Short;
            _dtpFrom.Width = 110;
            _dtpFrom.ShowCheckBox = true;
            _dtpFrom.Margin = new Padding(3, 8, 3, 0);
            _dtpFrom.Value = DateTime.Now.AddMonths(-1);

            _dtpTo = new DateTimePicker();
            _dtpTo.Format = DateTimePickerFormat.Short;
            _dtpTo.Width = 110;
            _dtpTo.ShowCheckBox = true;
            _dtpTo.Margin = new Padding(3, 8, 3, 0);
            _dtpTo.Value = DateTime.Now.Date;

            // U2: Section/JobTitle filters over the same Employees join
            // (ENT4a pattern generalized to an attendance screen)
            Label lblSection = new Label();
            lblSection.Text = "القسم/القطاع:";
            lblSection.AutoSize = true;
            lblSection.Margin = new Padding(3, 10, 3, 0);

            _cboSection = new ComboBox();
            _cboSection.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboSection.Width = 130;
            _cboSection.Margin = new Padding(3, 8, 3, 0);
            _cboSection.Items.Add("كل الأقسام");
            _sections = OrganizationBLL.Sections(null, false);
            foreach (Section section in _sections)
            {
                _cboSection.Items.Add(section.SectionName);
            }
            _cboSection.SelectedIndex = 0;

            Label lblJobTitle = new Label();
            lblJobTitle.Text = "المسمى:";
            lblJobTitle.AutoSize = true;
            lblJobTitle.Margin = new Padding(3, 10, 3, 0);

            _cboJobTitle = new ComboBox();
            _cboJobTitle.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboJobTitle.Width = 130;
            _cboJobTitle.Margin = new Padding(3, 8, 3, 0);
            _cboJobTitle.Items.Add("كل المسميات");
            _jobTitles = OrganizationBLL.JobTitles(false);
            foreach (JobTitle jobTitle in _jobTitles)
            {
                _cboJobTitle.Items.Add(jobTitle.TitleName);
            }
            _cboJobTitle.SelectedIndex = 0;
            _cboSection.SelectedIndexChanged += delegate { Reload(); };
            _cboJobTitle.SelectedIndexChanged += delegate { Reload(); };

            Button btnRefresh = new Button();
            btnRefresh.Text = "تحديث";
            btnRefresh.Height = 30;
            btnRefresh.Click += delegate { Reload(); };
            Theme.StyleSecondaryButton(btnRefresh);
            _txtEmployee.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    Reload();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            _btnDelete = new Button();
            _btnDelete.Text = "حذف الاستثناء";
            _btnDelete.Height = 30;
            _btnDelete.Click += delegate { OnDeleteClick(); };
            Theme.StyleDangerButton(_btnDelete);

            toolbar.Controls.Add(_cboType);
            toolbar.Controls.Add(lblType);
            toolbar.Controls.Add(lblEmployee);
            toolbar.Controls.Add(_txtEmployee);
            toolbar.Controls.Add(_dtpFrom);
            toolbar.Controls.Add(_dtpTo);
            toolbar.Controls.Add(lblSection);
            toolbar.Controls.Add(_cboSection);
            toolbar.Controls.Add(lblJobTitle);
            toolbar.Controls.Add(_cboJobTitle);
            toolbar.Controls.Add(btnRefresh);
            toolbar.Controls.Add(_btnDelete);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            ContextMenuStrip gridMenu = new ContextMenuStrip();
            gridMenu.RightToLeft = RightToLeft.Yes;
            gridMenu.Font = Theme.Font(9.5f);
            ToolStripMenuItem miDelete = new ToolStripMenuItem("حذف الاستثناء");
            miDelete.Click += delegate { OnDeleteClick(); };
            ToolStripMenuItem miPrint = new ToolStripMenuItem("طباعة");
            miPrint.Click += delegate { GridPrintHelper.Print(_grid, "سجل استثناءات الحضور"); };
            gridMenu.Items.Add(miDelete);
            gridMenu.Items.Add(new ToolStripSeparator());
            gridMenu.Items.Add(miPrint);
            _grid.ContextMenuStrip = gridMenu;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد استثناءات حضور في الفترة المحددة.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            _btnDelete.Enabled = AppContext.HasPermission("Attendance.Edit");
            Reload();
        }

        private AttendanceExceptionView SelectedRow()
        {
            if (_grid.CurrentRow == null)
            {
                return null;
            }
            return _grid.CurrentRow.Tag as AttendanceExceptionView;
        }

        private int? ResolveEmployee()
        {
            return EmployeeResolve.ToId(_txtEmployee.Text);
        }

        private int? SelectedSectionId()
        {
            if (_cboSection == null || _cboSection.SelectedIndex <= 0 ||
                _sections == null || _cboSection.SelectedIndex > _sections.Count)
            {
                return null;
            }
            return _sections[_cboSection.SelectedIndex - 1].SectionId;
        }

        private int? SelectedJobTitleId()
        {
            if (_cboJobTitle == null || _cboJobTitle.SelectedIndex <= 0 ||
                _jobTitles == null || _cboJobTitle.SelectedIndex > _jobTitles.Count)
            {
                return null;
            }
            return _jobTitles[_cboJobTitle.SelectedIndex - 1].JobTitleId;
        }

        private void Reload()
        {
            try
            {
                string excType = TypeCodes[_cboType.SelectedIndex >= 0 ? _cboType.SelectedIndex : 0];
                int? employeeId = ResolveEmployee();
                DateTime? fromDate = _dtpFrom.Checked ? (DateTime?)_dtpFrom.Value.Date : null;
                DateTime? toDate = _dtpTo.Checked ? (DateTime?)_dtpTo.Value.Date : null;
                _rows = AttendanceExceptionBLL.Browse(employeeId, fromDate, toDate, excType,
                    SelectedSectionId(), SelectedJobTitleId());
                _grid.Columns.Clear();
                _grid.Rows.Clear();

                AddColumn("EmployeeCode", "الكود", 70);
                AddColumn("EmployeeName", "الموظف", 170);
                AddColumn("AttDate", "اليوم", 95);
                AddColumn("Type", "النوع", 140);
                AddColumn("ExcValue", "القيمة", 80);
                AddColumn("Source", "المصدر", 90);
                AddColumn("CreatedAt", "أُضيف في", 110);

                foreach (AttendanceExceptionView row in _rows)
                {
                    int rowIndex = _grid.Rows.Add();
                    DataGridViewRow gridRow = _grid.Rows[rowIndex];
                    gridRow.Tag = row;
                    gridRow.Cells["EmployeeCode"].Value = row.EmployeeCode;
                    gridRow.Cells["EmployeeName"].Value = row.EmployeeName;
                    gridRow.Cells["AttDate"].Value = row.AttDate == null ? "" :
                        row.AttDate.Value.ToString("yyyy-MM-dd");
                    gridRow.Cells["Type"].Value = AttendanceExceptionBLL.TypeName(row.ExcType);
                    gridRow.Cells["ExcValue"].Value = row.ExcValue == null ? "" :
                        row.ExcValue.Value.ToString();
                    gridRow.Cells["Source"].Value = row.IsManual ? "يدوي" : "المحرك";
                    gridRow.Cells["CreatedAt"].Value = row.CreatedAt == null ? "" :
                        row.CreatedAt.Value.ToString("yyyy-MM-dd HH:mm");
                }
                ListScreens.UpdateCount(_lblCount, _grid.Rows.Count);
                ListScreens.UpdateEmpty(_lblEmpty, _grid, _grid.Rows.Count);
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmAttendanceExceptions.Reload");
                Theme.ShowError("حدث خطأ أثناء تحميل سجل الاستثناءات.");
            }
        }

        private void OnDeleteClick()
        {
            AttendanceExceptionView row = SelectedRow();
            if (row == null)
            {
                Theme.ShowInfo("اختر استثناء من القائمة أولاً.");
                return;
            }
            if (!row.IsManual)
            {
                Theme.ShowInfo("هذا الاستثناء مولَّد من محرك الحضور — أعِد حساب الفترة بدلاً من حذفه يدوياً.");
                return;
            }
            if (!Theme.Confirm("حذف الاستثناء اليدوي لليوم " + (row.AttDate == null ? "" : row.AttDate.Value.ToString("yyyy-MM-dd")) +
                " للموظف " + row.EmployeeName + "؟"))
            {
                return;
            }
            try
            {
                AttendanceExceptionBLL.DeleteManual(row.ExceptionId);
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmAttendanceExceptions.OnDeleteClick");
                Theme.ShowError("حدث خطأ أثناء حذف الاستثناء.");
            }
        }

        private void AddColumn(string name, string header, int fillWeight)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.Name = name;
            column.HeaderText = header;
            column.FillWeight = fillWeight;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            _grid.Columns.Add(column);
        }
    }
}
