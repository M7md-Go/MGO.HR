using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveEngine;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.UI.UI
{
    /// <summary>
    /// Sick-cycle viewer (rule 9): the stored 360-day cycles of one employee
    /// (anchored to the first work date) and the per-request slab splits
    /// recorded at posting time (rule 9.5) plus the reversals written when a
    /// posting is cancelled. Read-only documentation of the live cycle - all
    /// writes live in SickCycleBLL behind Leave.Post. Visible from the menu
    /// with the same key set as the balances screens
    /// (Leaves.Approve / Leaves.Balances); no new permission key.
    /// </summary>
    public class FrmSickCycles : Form
    {
        private int _employeeId;
        private TextBox _txtEmployee;
        private Label _lblEmployeeName;
        private Button _btnLoad;
        private DataGridView _gridCycles;
        private DataGridView _gridSlabs;
        private Label _lblCycleStatus;
        private List<SickCycleRecord> _cycleRows;
        private Label _lblCount;

        public FrmSickCycles()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied - RTL flow comes from the containers
            Text = "الدورات المرضية";
            ClientSize = new Size(1050, 600);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "الدورات المرضية — نافذة 360 يومًا من تاريخ أول عمل + شرائح كل طلب مُرحَّل";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 52;
            toolbar.BackColor = Theme.ToolbarColor;
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = false;
            toolbar.Padding = new Padding(6, 10, 6, 4);

            Label lblEmployee = new Label();
            lblEmployee.Text = "الموظف:";
            lblEmployee.AutoSize = true;
            lblEmployee.Margin = new Padding(3, 8, 3, 0);

            _txtEmployee = new TextBox();
            _txtEmployee.Width = 180;

            _lblEmployeeName = new Label();
            _lblEmployeeName.AutoSize = true;
            _lblEmployeeName.ForeColor = Theme.BodyTextColor;
            _lblEmployeeName.Margin = new Padding(3, 8, 3, 0);

            _btnLoad = new Button();
            _btnLoad.Text = "عرض الدورات";
            _btnLoad.Width = 120;
            Theme.StylePrimaryButton(_btnLoad);
            _btnLoad.Click += delegate { LoadCycles(); };

            toolbar.Controls.Add(lblEmployee);
            toolbar.Controls.Add(_txtEmployee);
            toolbar.Controls.Add(_lblEmployeeName);
            toolbar.Controls.Add(_btnLoad);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _lblCycleStatus = new Label();
            _lblCycleStatus.Dock = DockStyle.Top;
            _lblCycleStatus.Height = 26;
            _lblCycleStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblCycleStatus.ForeColor = Theme.BodyTextColor;
            _lblCycleStatus.Text = "الدورة الحالية: —";

            Label lblCyclesTitle = new Label();
            lblCyclesTitle.Dock = DockStyle.Top;
            lblCyclesTitle.Height = 24;
            lblCyclesTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblCyclesTitle.ForeColor = Theme.BodyTextColor;
            lblCyclesTitle.Text = "الدورات المسجَّلة (تُنشأ تلقائيًا عند أول ترحيل إجازة مرضية وتتجدد تقويميًا فقط):";

            _gridCycles = new DataGridView();
            StyleGrid(_gridCycles);
            _gridCycles.Dock = DockStyle.Top;
            _gridCycles.Height = 150;
            _gridCycles.SelectionChanged += delegate { OnCycleSelected(); };

            Label lblSlabsTitle = new Label();
            lblSlabsTitle.Dock = DockStyle.Top;
            lblSlabsTitle.Height = 24;
            lblSlabsTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblSlabsTitle.ForeColor = Theme.BodyTextColor;
            lblSlabsTitle.Text = "شرائح الاستهلاك داخل الدورة المحددة (الشريحة1 ≤ 15 يومًا، الشريحة2 ≤ 15، الشريحة3 حتى 30 حسب العمر):";

            _gridSlabs = new DataGridView();
            StyleGrid(_gridSlabs);
            _gridSlabs.Dock = DockStyle.Fill;

            _gridCycles.Columns.Add("CycleStart", "بداية الدورة");
            _gridCycles.Columns.Add("CycleEnd", "نهاية الدورة");
            _gridCycles.Columns.Add("CycleYears", "مدة التجدد (سنوات)");
            _gridCycles.Columns.Add("Consumed", "المستهلك (أيام)");
            _gridCycles.Columns.Add("Remaining", "المتبقي (أيام)");
            _gridCycles.Columns.Add("CreatedAt", "سُجِّلت");

            _gridSlabs.Columns.Add("FromDate", "من");
            _gridSlabs.Columns.Add("ToDate", "إلى");
            _gridSlabs.Columns.Add("Slab1", "الشريحة 1");
            _gridSlabs.Columns.Add("Slab2", "الشريحة 2");
            _gridSlabs.Columns.Add("Slab3", "الشريحة 3");
            _gridSlabs.Columns.Add("Total", "الإجمالي");
            _gridSlabs.Columns.Add("LeaveId", "رقم الطلب");
            _gridSlabs.Columns.Add("CreatedAt", "سُجِّلت");

            Controls.Add(_gridSlabs);
            Controls.Add(lblSlabsTitle);
            Controls.Add(_gridCycles);
            Controls.Add(lblCyclesTitle);
            Controls.Add(_lblCycleStatus);
            Controls.Add(toolbar);
            Controls.Add(header);

            _txtEmployee.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    LoadCycles();
                }
            };
        }

        private static void StyleGrid(DataGridView grid)
        {
            Theme.StyleGrid(grid);
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        private Employee ResolveEmployee()
        {
            string text = (_txtEmployee.Text ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return null;
            }
            EmployeeSearchFilter filter = new EmployeeSearchFilter();
            filter.Text = text;
            filter.IncludeArchived = true;
            filter.PageSize = 1;
            List<Employee> matches = EmployeeBLL.Search(filter);
            return matches.Count > 0 ? matches[0] : null;
        }

        private void LoadCycles()
        {
            try
            {
                if (_txtEmployee.Text.Trim().Length > 0)
                {
                    Employee employee = ResolveEmployee();
                    if (employee != null)
                    {
                        _employeeId = employee.EmployeeId;
                        _lblEmployeeName.Text = employee.FullNameAr;
                    }
                    else
                    {
                        _employeeId = 0;
                        _lblEmployeeName.Text = "لم يتم العثور على الموظف";
                    }
                }
                _gridCycles.Rows.Clear();
                _gridSlabs.Rows.Clear();
                _cycleRows = null;
                _lblCycleStatus.Text = "الدورة الحالية: —";
                if (_employeeId <= 0)
                {
                    ListScreens.UpdateCount(_lblCount, 0);
                    return;
                }
                _cycleRows = SickCycleBLL.CyclesFor(_employeeId);
                LeavePolicy policy = new LeavePolicy();
                foreach (SickCycleRecord cycle in _cycleRows)
                {
                    decimal consumed = SickCycleBLL.ConsumedDays(cycle.CycleId);
                    int rowIndex = _gridCycles.Rows.Add(
                        cycle.CycleStart == null ? "—" : cycle.CycleStart.Value.ToString("yyyy-MM-dd"),
                        cycle.CycleEnd == null ? "—" : cycle.CycleEnd.Value.ToString("yyyy-MM-dd"),
                        cycle.CycleYears == null ? "—" : cycle.CycleYears.Value.ToString(),
                        consumed.ToString(),
                        (policy.SickCycleDays - consumed).ToString(),
                        cycle.CreatedAt == null ? "—" : cycle.CreatedAt.Value.ToString("yyyy-MM-dd HH:mm"));
                    _gridCycles.Rows[rowIndex].Tag = cycle;
                }
                if (_cycleRows.Count == 0)
                {
                    _lblCycleStatus.Text = "لا توجد دورة مرضية مسجَّلة لهذا الموظف — تُنشأ تلقائيًا عند أول ترحيل إجازة مرضية.";
                }
                else if (_gridCycles.Rows.Count > 0)
                {
                    _gridCycles.CurrentCell = _gridCycles.Rows[_gridCycles.Rows.Count - 1].Cells[0];
                }
                ListScreens.UpdateCount(_lblCount, _gridCycles.Rows.Count);
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmSickCycles.LoadCycles");
                Theme.ShowError("حدث خطأ أثناء تحميل الدورات المرضية.");
            }
        }

        private void OnCycleSelected()
        {
            try
            {
                _gridSlabs.Rows.Clear();
                if (_gridCycles.CurrentRow == null || _cycleRows == null ||
                    _gridCycles.CurrentRow.Index >= _cycleRows.Count)
                {
                    return;
                }
                SickCycleRecord cycle = _cycleRows[_gridCycles.CurrentRow.Index];
                _lblCycleStatus.Text = "الدورة الحالية: " + SickCycleBLL.Describe(cycle);
                List<SickConsumptionRecord> slabs = SickCycleBLL.ConsumptionsFor(cycle.CycleId);
                foreach (SickConsumptionRecord record in slabs)
                {
                    decimal total = (record.Slab1Days ?? 0m) + (record.Slab2Days ?? 0m) + (record.Slab3Days ?? 0m);
                    _gridSlabs.Rows.Add(
                        record.FromDate == null ? "—" : record.FromDate.Value.ToString("yyyy-MM-dd"),
                        record.ToDate == null ? "—" : record.ToDate.Value.ToString("yyyy-MM-dd"),
                        (record.Slab1Days ?? 0m).ToString(),
                        (record.Slab2Days ?? 0m).ToString(),
                        (record.Slab3Days ?? 0m).ToString(),
                        total.ToString(),
                        record.LeaveId == null ? "—" : record.LeaveId.Value.ToString(),
                        record.CreatedAt == null ? "—" : record.CreatedAt.Value.ToString("yyyy-MM-dd HH:mm"));
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmSickCycles.OnCycleSelected");
                Theme.ShowError("حدث خطأ أثناء تحميل شرائح الاستهلاك.");
            }
        }
    }
}
