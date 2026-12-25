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
    /// Hourly permissions screen (master-prompt rule 12 / report 16-17):
    /// register, approve and reject exit-or-late permissions of one or two
    /// hours with the monthly cap enforced inside the DAL transaction and the
    /// deduction mode captured at registration. Listing needs
    /// "Leaves.Permissions" or "Leaves.Approve"; approving/rejecting needs
    /// "Leaves.Permissions" (the gate also lives inside LeavePermissionBLL -
    /// hiding buttons is never the only check).
    /// </summary>
    public class FrmLeavePermissions : Form
    {
        private TextBox _txtEmployee;
        private DateTimePicker _dtpFrom;
        private DateTimePicker _dtpTo;
        private Button _btnRefresh;
        private Button _btnAdd;
        private Button _btnApprove;
        private Button _btnReject;
        private DataGridView _grid;
        private List<LeavePermission> _rows;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmLeavePermissions()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied - RTL flow comes from the containers
            Text = "الأذونات بالساعات";
            ClientSize = new Size(950, 560);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "الأذونات بالساعات — الحد الشهري ونمط الخصم من إعدادات النظام، وكل إذن يوثّق بنمطه وقت التسجيل";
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
            _dtpTo.Value = DateTime.Now.AddMonths(1);

            _btnRefresh = new Button();
            _btnRefresh.Text = "تحديث";
            _btnRefresh.Height = 30;
            Theme.StyleSecondaryButton(_btnRefresh);
            _btnRefresh.Click += delegate { Reload(); };
            _txtEmployee.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    Reload();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            _btnAdd = new Button();
            _btnAdd.Text = "تسجيل إذن";
            _btnAdd.Height = 30;
            Theme.StyleSecondaryButton(_btnAdd);
            _btnAdd.Click += delegate { OnAddClick(); };

            _btnApprove = new Button();
            _btnApprove.Text = "اعتماد";
            _btnApprove.Height = 30;
            Theme.StyleSuccessButton(_btnApprove);
            _btnApprove.Click += delegate { OnApproveClick(); };

            _btnReject = new Button();
            _btnReject.Text = "رفض";
            _btnReject.Height = 30;
            Theme.StyleDangerButton(_btnReject);
            _btnReject.Click += delegate { OnRejectClick(); };

            toolbar.Controls.Add(lblEmployee);
            toolbar.Controls.Add(_txtEmployee);
            toolbar.Controls.Add(_dtpFrom);
            toolbar.Controls.Add(_dtpTo);
            toolbar.Controls.Add(_btnRefresh);
            toolbar.Controls.Add(_btnAdd);
            toolbar.Controls.Add(_btnApprove);
            toolbar.Controls.Add(_btnReject);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            Theme.StyleStatusColumn(_grid, "Status"); // status color pill (معلّق/معتمد/مرفوض)
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.SelectionChanged += delegate { UpdateStatusIndicators(); };

            ContextMenuStrip gridMenu = new ContextMenuStrip();
            gridMenu.RightToLeft = RightToLeft.Yes;
            gridMenu.Font = Theme.Font(9.5f);
            ToolStripMenuItem miApprove = new ToolStripMenuItem("اعتماد");
            miApprove.Click += delegate { OnApproveClick(); };
            ToolStripMenuItem miReject = new ToolStripMenuItem("رفض");
            miReject.Click += delegate { OnRejectClick(); };
            ToolStripMenuItem miPrint = new ToolStripMenuItem("طباعة");
            miPrint.Click += delegate { GridPrintHelper.Print(_grid, "سجل الأذونات بالساعات"); };
            gridMenu.Items.Add(miApprove);
            gridMenu.Items.Add(miReject);
            gridMenu.Items.Add(new ToolStripSeparator());
            gridMenu.Items.Add(miPrint);
            _grid.ContextMenuStrip = gridMenu;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد تصاريح إجازة في الفترة المحددة.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            _btnApprove.Enabled = AppContext.HasPermission("Leaves.Permissions");
            _btnReject.Enabled = AppContext.HasPermission("Leaves.Permissions");
            Reload();
        }

        private LeavePermission Selected()
        {
            if (_grid.CurrentRow == null)
            {
                return null;
            }
            return _grid.CurrentRow.Tag as LeavePermission;
        }

        private void UpdateStatusIndicators()
        {
            LeavePermission permission = Selected();
            if (permission == null)
            {
                return;
            }
            if (permission.Status == LeavePermissionBLL.StatusApproved)
            {
                _grid.CurrentRow.DefaultCellStyle.BackColor = Theme.StatusOk;
            }
            else if (permission.Status == LeavePermissionBLL.StatusRejected)
            {
                _grid.CurrentRow.DefaultCellStyle.BackColor = Theme.StatusBad;
            }
            else
            {
                _grid.CurrentRow.DefaultCellStyle.BackColor = Theme.StatusWarn;
            }
        }

        private int? ResolveEmployee()
        {
            return EmployeeResolve.ToId(_txtEmployee.Text);
        }

        private void Reload()
        {
            try
            {
                int? employeeId = ResolveEmployee();
                DateTime? fromDate = _dtpFrom.Checked ? (DateTime?)_dtpFrom.Value.Date : null;
                DateTime? toDate = _dtpTo.Checked ? (DateTime?)_dtpTo.Value.Date : null;
                _rows = LeavePermissionBLL.List(employeeId, fromDate, toDate);
                _grid.Columns.Clear();
                _grid.Rows.Clear();

                AddColumn("EmployeeName", "الموظف", 150);
                AddColumn("PermissionDate", "التاريخ", 85);
                AddColumn("Hours", "الساعات", 65);
                AddColumn("Status", "الحالة", 75);
                AddColumn("DeductMode", "نمط الخصم", 80);
                AddColumn("DeductedDays", "الأيام المخصومة", 90);
                AddColumn("ApprovedBy", "المُعتمِد", 90);
                AddColumn("Reason", "السبب", 160);
                AddColumn("CreatedAt", "سُجّل في", 110);

                foreach (LeavePermission permission in _rows)
                {
                    int rowIndex = _grid.Rows.Add();
                    DataGridViewRow row = _grid.Rows[rowIndex];
                    row.Tag = permission;
                    row.Cells["EmployeeName"].Value = permission.EmployeeName;
                    row.Cells["PermissionDate"].Value = permission.PermissionDate == null ? null :
                        permission.PermissionDate.Value.ToString("yyyy-MM-dd");
                    row.Cells["Hours"].Value = permission.Hours == null ? null :
                        permission.Hours.Value.ToString("0.##");
                    row.Cells["Status"].Value = TranslateStatus(permission.Status);
                    row.Cells["DeductMode"].Value = permission.DeductMode == "A" ? "A — من أول إذن" : "B — تجميع الساعات";
                    row.Cells["DeductedDays"].Value = permission.DeductedDays == null ? null :
                        permission.DeductedDays.Value.ToString("0.##");
                    row.Cells["ApprovedBy"].Value = UserNames.For(permission.ApprovedBy);
                    row.Cells["Reason"].Value = permission.Reason;
                    row.Cells["CreatedAt"].Value = permission.CreatedAt == null ? null :
                        permission.CreatedAt.Value.ToString("yyyy-MM-dd HH:mm");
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
                Logger.LogError(unexpected, "FrmLeavePermissions.Reload");
                Theme.ShowError("حدث خطأ أثناء تحميل الأذونات.");
            }
        }

        private void OnAddClick()
        {
            FrmLeavePermissionEdit dialog = new FrmLeavePermissionEdit();
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                Reload();
            }
        }

        private void OnApproveClick()
        {
            LeavePermission permission = Selected();
            if (permission == null)
            {
                Theme.ShowInfo("اختر إذنًا من القائمة أولًا.");
                return;
            }
            if (permission.Status != LeavePermissionBLL.StatusPending)
            {
                Theme.ShowError("الاعتماد متاح للأذونات المعلّقة فقط.");
                return;
            }
            if (!Theme.Confirm("اعتماد إذن " + (permission.Hours ?? 0m).ToString("0.##") +
                " ساعة للموظف " + permission.EmployeeName + "؟ سيُحتسب الخصم وفق النمط المسجّل (" +
                (permission.DeductMode == "A" ? "A" : "B") + ")."))
            {
                return;
            }
            try
            {
                LeavePermissionBLL.Approve(permission.PermissionId);
                Theme.ShowInfo("تم اعتماد الإذن وتسجيل أثره.");
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeavePermissions.OnApproveClick");
                Theme.ShowError("حدث خطأ أثناء اعتماد الإذن.");
            }
        }

        private void OnRejectClick()
        {
            LeavePermission permission = Selected();
            if (permission == null)
            {
                Theme.ShowInfo("اختر إذنًا من القائمة أولًا.");
                return;
            }
            if (permission.Status != LeavePermissionBLL.StatusPending)
            {
                Theme.ShowError("الرفض متاح للأذونات المعلّقة فقط.");
                return;
            }
            if (!Theme.Confirm("رفض إذن " + (permission.Hours ?? 0m).ToString("0.##") +
                " ساعة للموظف " + permission.EmployeeName + "؟"))
            {
                return;
            }
            try
            {
                LeavePermissionBLL.Reject(permission.PermissionId);
                Theme.ShowInfo("تم رفض الإذن.");
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeavePermissions.OnRejectClick");
                Theme.ShowError("حدث خطأ أثناء رفض الإذن.");
            }
        }

        private static string TranslateStatus(string status)
        {
            if (status == LeavePermissionBLL.StatusApproved)
            {
                return "معتمد";
            }
            if (status == LeavePermissionBLL.StatusRejected)
            {
                return "مرفوض";
            }
            if (status == LeavePermissionBLL.StatusPending)
            {
                return "معلّق";
            }
            return status;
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
