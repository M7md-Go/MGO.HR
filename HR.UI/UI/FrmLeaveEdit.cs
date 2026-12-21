using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// Leave request add/edit dialog (rule 15): employee resolved by code or
    /// name, leave type from LeaveBLL.Types, inclusive start/end dates, reason
    /// and a live balance readout (quota / used / remaining for the selected
    /// type and start year). Validation and balance checks live in LeaveBLL.
    /// </summary>
    public class FrmLeaveEdit : Form
    {
        private readonly int? _leaveId;
        private int _employeeId;
        private TextBox _txtEmployee;
        private Label _lblEmployeeName;
        private ComboBox _cboType;
        private Dictionary<int, string> _typeNames;
        private DateTimePicker _dtpStart;
        private DateTimePicker _dtpEnd;
        private TextBox _txtReason;
        private Label _lblBalance;
        private Label _lblStatus;
        private Button _btnSave;
        private Button _btnCancel;

        public FrmLeaveEdit(int? leaveId)
        {
            _leaveId = leaveId;
            _employeeId = 0;
            Theme.Apply(this);
            Text = leaveId == null ? "طلب إجازة جديد" : "تعديل طلب إجازة";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(470, 400);
            Theme.ApplyMinimumSize(this);

            Label lblEmployee = new Label();
            Theme.StyleFieldLabel(lblEmployee);
            lblEmployee.Text = "الموظف *:";

            _txtEmployee = new TextBox();
            Theme.StyleInput(_txtEmployee);
            _txtEmployee.Anchor = AnchorStyles.Left | AnchorStyles.Right;

            _lblEmployeeName = new Label();
            _lblEmployeeName.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _lblEmployeeName.Height = 20;
            _lblEmployeeName.ForeColor = Theme.BodyTextColor;

            Label lblType = new Label();
            Theme.StyleFieldLabel(lblType);
            lblType.Text = "نوع الإجازة *:";

            _cboType = new ComboBox();
            Theme.StyleInput(_cboType);
            _cboType.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboType.Anchor = AnchorStyles.Left | AnchorStyles.Right;

            Label lblStart = new Label();
            Theme.StyleFieldLabel(lblStart);
            lblStart.Text = "تاريخ البداية *:";

            _dtpStart = new DateTimePicker();
            _dtpStart.Format = DateTimePickerFormat.Short;
            _dtpStart.Anchor = AnchorStyles.Left | AnchorStyles.Right;

            Label lblEnd = new Label();
            Theme.StyleFieldLabel(lblEnd);
            lblEnd.Text = "تاريخ النهاية *:";

            _dtpEnd = new DateTimePicker();
            _dtpEnd.Format = DateTimePickerFormat.Short;
            _dtpEnd.Anchor = AnchorStyles.Left | AnchorStyles.Right;

            Label lblReason = new Label();
            Theme.StyleFieldLabel(lblReason);
            lblReason.Text = "السبب:";

            _txtReason = new TextBox();
            Theme.StyleInput(_txtReason);
            _txtReason.Multiline = true;
            _txtReason.Height = 60;
            _txtReason.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;

            _lblBalance = new Label();
            _lblBalance.Dock = DockStyle.Fill;
            _lblBalance.ForeColor = Theme.BodyTextColor;

            _lblStatus = new Label();
            _lblStatus.Dock = DockStyle.Fill;
            _lblStatus.ForeColor = Theme.StatusBad;

            _btnSave = new Button();
            _btnSave.Text = "حفظ";
            _btnSave.Width = 130;
            _btnSave.Click += delegate { OnSaveClick(); };
            Theme.StylePrimaryButton(_btnSave);

            _btnCancel = new Button();
            _btnCancel.Text = "إلغاء";
            _btnCancel.Width = 130;
            _btnCancel.DialogResult = DialogResult.Cancel;
            Theme.StyleSecondaryButton(_btnCancel);

            _cboType.SelectedIndexChanged += delegate { RefreshBalance(); };
            _dtpStart.ValueChanged += delegate { RefreshBalance(); };

            // phase 08 layout: absolute coordinates replaced by a two-column
            // table (label 130px / control stretch). Same visual order as the
            // old coordinates in the mirrored dialog: column zero renders at
            // the right edge; the cancel button stays at the right and save
            // at the left, exactly as before. All loading/validation/BLL
            // behavior is untouched.
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowCount = 15;
            int[] rowHeights = new int[] { 16, 30, 20, 8, 30, 8, 30, 8, 30, 8, 62, 8, 40, 40, 40 };
            for (int i = 0; i < rowHeights.Length; i++)
            {
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeights[i]));
            }
            grid.Padding = new Padding(20, 14, 20, 10);

            grid.Controls.Add(lblEmployee, 0, 1);
            grid.Controls.Add(_txtEmployee, 1, 1);
            grid.Controls.Add(_lblEmployeeName, 1, 2);
            grid.Controls.Add(lblType, 0, 4);
            grid.Controls.Add(_cboType, 1, 4);
            grid.Controls.Add(lblStart, 0, 6);
            grid.Controls.Add(_dtpStart, 1, 6);
            grid.Controls.Add(lblEnd, 0, 8);
            grid.Controls.Add(_dtpEnd, 1, 8);
            grid.Controls.Add(lblReason, 0, 10);
            grid.Controls.Add(_txtReason, 1, 10);
            grid.Controls.Add(_lblBalance, 0, 12);
            grid.SetColumnSpan(_lblBalance, 2);
            grid.Controls.Add(_lblStatus, 0, 13);
            grid.SetColumnSpan(_lblStatus, 2);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            // LeftToRight flow + inherited RTL reversal: the first control
            // lands at the right edge - cancel there, save to its left,
            // matching the old button coordinates.
            buttons.FlowDirection = FlowDirection.LeftToRight;
            buttons.WrapContents = false;
            buttons.AutoSize = true;
            buttons.Margin = new Padding(0, 3, 0, 0);
            buttons.Controls.Add(_btnCancel);
            buttons.Controls.Add(_btnSave);
            grid.Controls.Add(buttons, 0, 14);
            grid.SetColumnSpan(buttons, 2);

            // explicit tab order: employee -> type -> dates -> reason -> actions
            _txtEmployee.TabIndex = 0;
            _cboType.TabIndex = 1;
            _dtpStart.TabIndex = 2;
            _dtpEnd.TabIndex = 3;
            _txtReason.TabIndex = 4;
            _btnSave.TabIndex = 5;
            _btnCancel.TabIndex = 6;

            Controls.Add(grid);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;

            LoadTypes();
            if (_leaveId != null)
            {
                LoadLeave();
            }
            else
            {
                _dtpEnd.Value = DateTime.Now.Date;
                _dtpStart.Value = DateTime.Now.Date;
            }
            RefreshBalance();
        }

        private void LoadTypes()
        {
            try
            {
                _typeNames = new Dictionary<int, string>();
                foreach (LeaveType type in LeaveBLL.Types())
                {
                    _typeNames[type.LeaveTypeId] = type.TypeName + " (" + type.LeaveTypeCode + ")";
                }
                Theme.BindDictionary(_cboType, _typeNames);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeaveEdit.LoadTypes");
                Theme.ShowError("حدث خطأ أثناء تحميل أنواع الإجازات.");
            }
        }

        private void LoadLeave()
        {
            try
            {
                LeaveRequestView stored = LeaveBLL.GetById(_leaveId.Value);
                if (stored == null)
                {
                    Theme.ShowError("طلب الإجازة غير موجود.");
                    return;
                }
                _employeeId = stored.EmployeeId ?? 0;
                _txtEmployee.Text = stored.EmployeeCode;
                _lblEmployeeName.Text = stored.EmployeeName;
                if (_typeNames.ContainsKey(stored.LeaveTypeId ?? 0))
                {
                    _cboType.SelectedValue = stored.LeaveTypeId ?? 0;
                }
                _dtpStart.Value = stored.StartDate ?? DateTime.Now.Date;
                _dtpEnd.Value = stored.EndDate ?? DateTime.Now.Date;
                _txtReason.Text = stored.Reason;
                if (stored.Status != null && stored.Status != LeaveBLL.StatusPending)
                {
                    _txtEmployee.Enabled = false;
                    _cboType.Enabled = false;
                    _dtpStart.Enabled = false;
                    _dtpEnd.Enabled = false;
                    _btnSave.Enabled = false;
                    _lblStatus.Text = "حالة الطلب: " + (stored.Status == LeaveBLL.StatusApproved ? "معتمد" : "مرفوض") +
                        " — البيانات مقفلة." +
                        (string.IsNullOrEmpty(stored.RejectReason) ? string.Empty : " سبب الرفض: " + stored.RejectReason);
                    Text = "عرض طلب الإجازة";
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeaveEdit.LoadLeave");
                Theme.ShowError("حدث خطأ أثناء تحميل بيانات الطلب.");
            }
        }

        private void RefreshBalance()
        {
            _lblBalance.Text = "";
            int employeeId = _employeeId;
            if (employeeId <= 0)
            {
                return;
            }
            object selected = _cboType.SelectedValue;
            int leaveTypeId = selected is int ? (int)selected : 0;
            if (leaveTypeId <= 0)
            {
                return;
            }
            try
            {
                LeaveBalance balance = LeaveBLL.GetOrInitBalance(employeeId,
                    LeaveBLL.BalanceYearFor(_dtpStart.Value.Date), leaveTypeId);
                _lblBalance.Text = "رصيد السنة المالية: الحصة " + (balance.QuotaDays ?? 0) +
                    " يومًا | المستخدم " + (balance.UsedDays ?? 0) +
                    " يومًا | المتبقي " + (balance.Remaining ?? 0) + " يومًا";
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeaveEdit.RefreshBalance");
            }
        }

        private Employee ResolveEmployee()
        {
            string resolveError;
            Employee employee = EmployeeResolve.FromText(_txtEmployee.Text, out resolveError);
            if (resolveError != null)
            {
                throw new BusinessException(resolveError);
            }
            return employee;
        }

        private void OnSaveClick()
        {
            try
            {
                Employee employee = ResolveEmployee();
                if (employee == null)
                {
                    Theme.ShowError("لم يتم العثور على الموظف — أدخل كودًا أو اسمًا صحيحًا.");
                    return;
                }
                _employeeId = employee.EmployeeId;
                _lblEmployeeName.Text = employee.FullNameAr + " (" + employee.EmployeeCode + ")";
                object selected = _cboType.SelectedValue;
                int leaveTypeId = selected is int ? (int)selected : 0;

                LeaveRequest request = new LeaveRequest();
                request.EmployeeId = _employeeId;
                request.LeaveTypeId = leaveTypeId;
                request.StartDate = _dtpStart.Value.Date;
                request.EndDate = _dtpEnd.Value.Date;
                request.Reason = (_txtReason.Text ?? string.Empty).Trim();

                // Master-prompt rule 14 - show the REVIEW-severity conflicts
                // (mission / permission / precondition) BEFORE saving so the
                // user decides with the facts in front of them. Block-severity
                // conflicts are enforced again inside LeaveBLL.Create/Update
                // (the UI check is never the only line of defence).
                List<LeaveConflict> conflicts = LeaveConflictBLL.Check(
                    request.EmployeeId ?? 0, request.StartDate ?? DateTime.MinValue,
                    request.EndDate ?? DateTime.MinValue, _leaveId);
                List<string> reviews = new List<string>();
                foreach (LeaveConflict conflict in conflicts)
                {
                    if (conflict != null && conflict.Severity == LeaveConflictBLL.SeverityReview)
                    {
                        reviews.Add(conflict.Message);
                    }
                }
                if (reviews.Count > 0)
                {
                    StringBuilder detail = new StringBuilder();
                    foreach (string review in reviews)
                    {
                        detail.Append("\u2022 ").Append(review).Append("\n");
                    }
                    if (!Theme.Confirm("يوجد تعارضات تحتاج مراجعة:\n" + detail.ToString() + "\nهل تريد المتابعة؟"))
                    {
                        return;
                    }
                }

                if (_leaveId == null)
                {
                    LeaveBLL.Create(request);
                }
                else
                {
                    LeaveBLL.Update(_leaveId.Value, request);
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
                Logger.LogError(unexpected, "FrmLeaveEdit.OnSaveClick");
                Theme.ShowError("حدث خطأ أثناء حفظ طلب الإجازة.");
            }
        }
    }
}
