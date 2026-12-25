using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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
    /// Part-time periods screen (master-prompt rule 11): the per-period
    /// work/salary/entitlement ratios that drive the annual entitlement
    /// engine (never a constant 65% in code), with the engine preview of the
    /// affected fiscal year (rule 11.3). Everything is gated by
    /// "Leaves.PartTime" and the BLL re-checks it on every operation.
    /// </summary>
    public class FrmPartTime : Form
    {
        private TextBox _txtEmployee;
        private Button _btnLoad;
        private Button _btnAdd;
        private Button _btnEdit;
        private Button _btnPreview;
        private DataGridView _grid;
        private List<PartTimePeriod> _rows;
        private Label _lblCount;
        private Label _lblEmpty;
        private int? _employeeId;
        private string _employeeName;

        public FrmPartTime()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied - RTL flow comes from the containers
            Text = "العمل بعض الوقت";
            ClientSize = new Size(950, 560);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "فترات العمل بعض الوقت — كل فترة بنسبها المستقلة (وقت العمل / الأجر / استحقاق الاعتيادية / استحقاق العارضة)";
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
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = true;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            Label lblEmployee = new Label();
            lblEmployee.Text = "الموظف:";
            lblEmployee.AutoSize = true;
            lblEmployee.Margin = new Padding(3, 10, 3, 0);

            _txtEmployee = new TextBox();
            _txtEmployee.Width = 180;
            _txtEmployee.Margin = new Padding(3, 8, 3, 0);

            _btnLoad = new Button();
            _btnLoad.Text = "عرض الفترات";
            _btnLoad.Height = 30;
            Theme.StylePrimaryButton(_btnLoad);
            _btnLoad.Click += delegate { LoadPeriods(); };
            _txtEmployee.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    LoadPeriods();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            _btnAdd = new Button();
            _btnAdd.Text = "إضافة فترة";
            _btnAdd.Height = 30;
            Theme.StyleSecondaryButton(_btnAdd);
            _btnAdd.Click += delegate { OnAddClick(); };

            _btnEdit = new Button();
            _btnEdit.Text = "تعديل";
            _btnEdit.Height = 30;
            Theme.StyleSecondaryButton(_btnEdit);
            _btnEdit.Click += delegate { OnEditClick(); };

            _btnPreview = new Button();
            _btnPreview.Text = "معاينة الاستحقاق";
            _btnPreview.Height = 30;
            Theme.StyleSecondaryButton(_btnPreview);
            _btnPreview.Click += delegate { OnPreviewClick(); };

            toolbar.Controls.Add(lblEmployee);
            toolbar.Controls.Add(_txtEmployee);
            toolbar.Controls.Add(_btnLoad);
            toolbar.Controls.Add(_btnAdd);
            toolbar.Controls.Add(_btnEdit);
            toolbar.Controls.Add(_btnPreview);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد فترات دوام جزئي للموظف المحدد.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            bool canManage = AppContext.HasPermission("Leaves.PartTime");
            _btnAdd.Enabled = canManage;
            _btnEdit.Enabled = canManage;
            _btnPreview.Enabled = canManage || AppContext.HasPermission("Leaves.Approve");
            ReloadEmpty();
        }

        private void ReloadEmpty()
        {
            _grid.Columns.Clear();
            _grid.Rows.Clear();
            AddColumn("StartDate", "من", 85);
            AddColumn("EndDate", "إلى", 85);
            AddColumn("WorkRatio", "نسبة وقت العمل", 95);
            AddColumn("SalaryRatio", "نسبة الأجر", 85);
            AddColumn("OrdinaryRatio", "استحقاق الاعتيادية", 110);
            AddColumn("CasualRatio", "استحقاق العارضة", 110);
            AddColumn("DecisionNo", "رقم القرار", 90);
            AddColumn("Notes", "ملاحظات", 160);
            AddColumn("CreatedBy", "سجّله", 90);
            AddColumn("CreatedAt", "في", 110);
        }

        private void LoadPeriods()
        {
            try
            {
                string resolveError;
                Employee employee = EmployeeResolve.FromText(_txtEmployee.Text, out resolveError);
                if (resolveError != null)
                {
                    throw new BusinessException(resolveError);
                }
                if (employee == null)
                {
                    Theme.ShowInfo("أدخل كود الموظف أو اسمه لعرض فتراته.");
                    return;
                }
                _employeeId = employee.EmployeeId;
                _employeeName = employee.FullNameAr + " (" + employee.EmployeeCode + ")";
                _rows = PartTimeBLL.ListByEmployee(_employeeId.Value);
                ReloadGrid();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmPartTime.LoadPeriods");
                Theme.ShowError("حدث خطأ أثناء تحميل فترات العمل بعض الوقت.");
            }
        }

        private void ReloadGrid()
        {
            _grid.Rows.Clear();
            foreach (PartTimePeriod period in _rows)
            {
                int rowIndex = _grid.Rows.Add();
                DataGridViewRow row = _grid.Rows[rowIndex];
                row.Tag = period;
                row.Cells["StartDate"].Value = period.StartDate == null ? null :
                    period.StartDate.Value.ToString("yyyy-MM-dd");
                row.Cells["EndDate"].Value = period.EndDate == null ? null :
                    period.EndDate.Value.ToString("yyyy-MM-dd");
                row.Cells["WorkRatio"].Value = FormatRatio(period.WorkRatio);
                row.Cells["SalaryRatio"].Value = FormatRatio(period.SalaryRatio);
                row.Cells["OrdinaryRatio"].Value = FormatRatio(period.OrdinaryRatio);
                row.Cells["CasualRatio"].Value = FormatRatio(period.CasualRatio);
                row.Cells["DecisionNo"].Value = period.DecisionNo;
                row.Cells["Notes"].Value = period.Notes;
                row.Cells["CreatedBy"].Value = UserNames.For(period.CreatedBy);
                row.Cells["CreatedAt"].Value = period.CreatedAt == null ? null :
                    period.CreatedAt.Value.ToString("yyyy-MM-dd HH:mm");
            }
            ListScreens.UpdateCount(_lblCount, _grid.Rows.Count);
            ListScreens.UpdateEmpty(_lblEmpty, _grid, _grid.Rows.Count);
        }

        private static string FormatRatio(decimal? ratio)
        {
            if (ratio == null)
            {
                return "افتراضي (100%)";
            }
            return (ratio.Value * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }

        private PartTimePeriod Selected()
        {
            if (_grid.CurrentRow == null)
            {
                return null;
            }
            return _grid.CurrentRow.Tag as PartTimePeriod;
        }

        private void OnAddClick()
        {
            if (_employeeId == null)
            {
                Theme.ShowInfo("اعرض فترات الموظف أولًا لتحديد الموظف قبل إضافة فترة.");
                return;
            }
            FrmPartTimeEdit dialog = new FrmPartTimeEdit(null, _employeeId, _employeeName);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _rows = PartTimeBLL.ListByEmployee(_employeeId.Value);
                ReloadGrid();
            }
        }

        private void OnEditClick()
        {
            PartTimePeriod period = Selected();
            if (period == null)
            {
                Theme.ShowInfo("اختر فترة من القائمة أولًا.");
                return;
            }
            FrmPartTimeEdit dialog = new FrmPartTimeEdit(period, _employeeId, _employeeName);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _rows = PartTimeBLL.ListByEmployee(_employeeId.Value);
                ReloadGrid();
            }
        }

        private void OnPreviewClick()
        {
            if (_employeeId == null)
            {
                Theme.ShowInfo("اعرض فترات الموظف أولًا ثم عاين استحقاقه.");
                return;
            }
            try
            {
                int year = LeaveBLL.BalanceYearFor(DateTime.Now);
                decimal baseOrdinary = 0m;
                decimal baseCasual = 0m;
                List<LeaveType> types = LeaveBLL.Types();
                List<string> codes = LeaveBLL.BalanceTypeCodes();
                foreach (LeaveType type in types)
                {
                    if (!LeaveBLL.IsBalanceType(type))
                    {
                        continue;
                    }
                    int position = -1;
                    for (int i = 0; i < codes.Count; i++)
                    {
                        if (string.Equals(codes[i], type.LeaveTypeCode, StringComparison.OrdinalIgnoreCase))
                        {
                            position = i;
                            break;
                        }
                    }
                    LeaveBalance balance = LeaveBLL.GetOrInitBalance(_employeeId.Value, year, type.LeaveTypeId);
                    if (position == 0)
                    {
                        baseOrdinary = balance.QuotaDays ?? 0m;
                    }
                    else if (position == 1 && baseCasual == 0m)
                    {
                        baseCasual = balance.QuotaDays ?? 0m;
                    }
                }
                EntitlementResult result = PartTimeBLL.EntitlementPreview(
                    _employeeId.Value, year, baseOrdinary, baseCasual);
                if (!result.Allowed)
                {
                    Theme.ShowError(result.RejectReason);
                    return;
                }
                string message = "معاينة استحقاق السنة المالية " + year + " — " + _employeeName + "\n\n" +
                    "الأساس الاعتيادي: " + result.BaseOrdinaryDays.ToString("0.##") + " يوم\n" +
                    "الاستحقاق الاعتيادي بعد النسب: " + result.OrdinaryRounded.ToString("0.##") + " يوم\n" +
                    "الأساس العارض: " + result.BaseCasualDays.ToString("0.##") + " يوم\n" +
                    "الاستحقاق العارض بعد النسب: " + result.CasualRounded.ToString("0.##") + " يوم";
                foreach (string note in result.Notes)
                {
                    message += "\n- " + note;
                }
                Theme.ShowInfo(message);
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmPartTime.OnPreviewClick");
                Theme.ShowError("حدث خطأ أثناء معاينة الاستحقاق.");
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
