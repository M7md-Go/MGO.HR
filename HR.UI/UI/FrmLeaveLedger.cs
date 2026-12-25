using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.UI.UI
{
    /// <summary>
    /// Leave balance ledger statement (master-prompt rule 5.4, report 3 of
    /// rule 21): the append-only movement history of the leave balances -
    /// every deduction, cancellation, adjustment, carry-forward and permission
    /// deduction with the balance before/after, the responsible user and the
    /// request reference. Read-only by design: corrections are reverse
    /// entries, never edits. Filtered by employee (fixed from the caller),
    /// leave type and fiscal year. The permission check lives inside
    /// LeaveWorkflowBLL.Entries (Leave.Post / Leaves.Adjust / Leaves.Approve /
    /// Leaves.Balances).
    /// </summary>
    public class FrmLeaveLedger : Form
    {
        private int? _employeeId;
        private string _employeeName;
        private ComboBox _cboType;
        private NumericUpDown _numYear;
        private CheckBox _chkAllYears;
        private Button _btnRefresh;
        private Button _btnPrint;
        private DataGridView _grid;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmLeaveLedger(int? employeeId, string employeeName)
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied - RTL flow comes from the containers
            _employeeId = employeeId;
            _employeeName = employeeName;
            Text = "دفتر حركات أرصدة الإجازات";
            ClientSize = new Size(1000, 560);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = string.IsNullOrEmpty(employeeName) ?
                "دفتر حركات الأرصدة — كل الحركات موثّقة ولا تُعدَّل أبدًا" :
                "دفتر حركات الأرصدة — " + employeeName;
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 84;
            toolbar.BackColor = Theme.ToolbarColor;
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = false;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            Label lblType = new Label();
            lblType.Text = "نوع الإجازة:";
            lblType.AutoSize = true;
            lblType.Margin = new Padding(3, 10, 3, 0);

            _cboType = new ComboBox();
            _cboType.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboType.Width = 160;
            // LeaveType has no ToString override - bind the display member
            _cboType.DisplayMember = "TypeName";
            LeaveType allTypes = new LeaveType();
            allTypes.TypeName = "كل الأنواع";
            _cboType.Items.Add(allTypes);
            try
            {
                foreach (LeaveType type in LeaveBLL.Types())
                {
                    _cboType.Items.Add(type);
                }
            }
            catch (Exception typeLoadError)
            {
                Logger.LogError(typeLoadError, "FrmLeaveLedger.ctor");
            }
            _cboType.SelectedIndex = 0;
            _cboType.Margin = new Padding(3, 8, 3, 0);

            _chkAllYears = new CheckBox();
            _chkAllYears.Text = "كل السنوات";
            _chkAllYears.AutoSize = true;
            _chkAllYears.Checked = true;
            _chkAllYears.Margin = new Padding(3, 10, 3, 0);
            _chkAllYears.CheckedChanged += delegate { _numYear.Enabled = !_chkAllYears.Checked; };

            Label lblYear = new Label();
            lblYear.Text = "السنة المالية:";
            lblYear.AutoSize = true;
            lblYear.Margin = new Padding(3, 10, 3, 0);

            _numYear = new NumericUpDown();
            _numYear.Minimum = 2000;
            _numYear.Maximum = 2100;
            _numYear.Value = LeaveBLL.BalanceYearFor(DateTime.Now);
            _numYear.Width = 80;
            _numYear.Enabled = false;
            _numYear.Margin = new Padding(3, 8, 3, 0);

            _btnRefresh = new Button();
            _btnRefresh.Text = "تحديث";
            _btnRefresh.Height = 30;
            _btnRefresh.Click += delegate { Reload(); };
            Theme.StyleSecondaryButton(_btnRefresh);

            _btnPrint = new Button();
            _btnPrint.Text = "طباعة";
            _btnPrint.Height = 30;
            _btnPrint.Click += delegate
            {
                GridPrintHelper.Print(_grid, "دفتر حركات أرصدة الإجازات" +
                    (string.IsNullOrEmpty(_employeeName) ? "" : " — " + _employeeName));
            };
            Theme.StyleSecondaryButton(_btnPrint);

            toolbar.Controls.Add(lblType);
            toolbar.Controls.Add(_cboType);
            toolbar.Controls.Add(_chkAllYears);
            toolbar.Controls.Add(lblYear);
            toolbar.Controls.Add(_numYear);
            toolbar.Controls.Add(_btnRefresh);
            toolbar.Controls.Add(_btnPrint);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد حركات رصيد للفلترة المحددة.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            Reload();
        }

        private int? SelectedLeaveTypeId()
        {
            LeaveType type = _cboType.SelectedItem as LeaveType;
            if (type == null || type.LeaveTypeId == 0)
            {
                return null; // the كل الأنواع placeholder
            }
            return (int?)type.LeaveTypeId;
        }

        private int? SelectedYear()
        {
            return _chkAllYears.Checked ? null : (int?)(int)_numYear.Value;
        }

        private void Reload()
        {
            try
            {
                List<LeaveLedgerEntry> entries = LeaveWorkflowBLL.Entries(
                    _employeeId, SelectedLeaveTypeId(), SelectedYear());
                _grid.Columns.Clear();
                _grid.Rows.Clear();

                AddColumn("CreatedAt", "التاريخ", 100);
                AddColumn("EntryKind", "نوع الحركة", 110);
                AddColumn("Amount", "القيمة (أيام)", 80);
                AddColumn("BalanceBefore", "الرصيد قبل", 80);
                AddColumn("BalanceAfter", "الرصيد بعد", 80);
                AddColumn("LeaveRef", "الطلب", 60);
                AddColumn("PermissionRef", "الإذن", 60);
                AddColumn("UserName", "المستخدم", 90);
                AddColumn("FiscalYear", "السنة", 55);
                AddColumn("Notes", "ملاحظات", 180);

                foreach (LeaveLedgerEntry entry in entries)
                {
                    int rowIndex = _grid.Rows.Add();
                    DataGridViewRow row = _grid.Rows[rowIndex];
                    row.Cells["CreatedAt"].Value = entry.CreatedAt == null ? null :
                        entry.CreatedAt.Value.ToString("yyyy-MM-dd HH:mm");
                    row.Cells["EntryKind"].Value = TranslateKind(entry.EntryKind);
                    row.Cells["Amount"].Value = entry.Amount == null ? null :
                        entry.Amount.Value.ToString("0.##");
                    row.Cells["BalanceBefore"].Value = entry.BalanceBefore == null ? null :
                        entry.BalanceBefore.Value.ToString("0.##");
                    row.Cells["BalanceAfter"].Value = entry.BalanceAfter == null ? null :
                        entry.BalanceAfter.Value.ToString("0.##");
                    row.Cells["LeaveRef"].Value = entry.LeaveId;
                    row.Cells["PermissionRef"].Value = entry.PermissionId;
                    row.Cells["UserName"].Value = entry.UserName;
                    row.Cells["FiscalYear"].Value = entry.FiscalYear;
                    row.Cells["Notes"].Value = entry.Notes;
                    // negative amounts are consumptions: shade them for a fast read
                    if (entry.Amount != null && entry.Amount.Value < 0m)
                    {
                        row.Cells["Amount"].Style.ForeColor = Theme.StatusBad;
                    }
                    else if (entry.Amount != null && entry.Amount.Value > 0m)
                    {
                        row.Cells["Amount"].Style.ForeColor = Theme.StatusOk;
                    }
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
                Logger.LogError(unexpected, "FrmLeaveLedger.Reload");
                Theme.ShowError("حدث خطأ أثناء تحميل دفتر الحركات.");
            }
        }

        private static string TranslateKind(string kind)
        {
            if (kind == LeaveWorkflowBLL.EntryDeduction)
            {
                return "خصم إجازة";
            }
            if (kind == LeaveWorkflowBLL.EntryCancellation)
            {
                return "إلغاء خصم";
            }
            if (kind == LeaveWorkflowBLL.EntryAdjustment)
            {
                return "تسوية إجازة";
            }
            if (kind == LeaveWorkflowBLL.EntryAdminCorrection)
            {
                return "تصحيح إداري";
            }
            if (kind == LeaveWorkflowBLL.EntryCarryForwardIn)
            {
                return "ترحيل رصيد (داخل)";
            }
            if (kind == LeaveWorkflowBLL.EntryCarryForwardOut)
            {
                return "ترحيل رصيد (خارج)";
            }
            if (kind == LeaveWorkflowBLL.EntryPermissionDeduction)
            {
                return "خصم أذونات";
            }
            if (kind == LeaveWorkflowBLL.EntryReturnAdjustment)
            {
                return "تسوية عودة مبكرة";
            }
            if (kind == LeaveWorkflowBLL.EntryOpeningBalance)
            {
                return "رصيد افتتاحي";
            }
            return kind;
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
