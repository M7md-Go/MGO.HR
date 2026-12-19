using System;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// Hourly-permission registration dialog (rule 12): employee, date, hours
    /// and reason. The 1-2h bounds and the monthly cap are enforced by
    /// LeavePermissionBLL/LeavePermissionDAL - this dialog only collects the
    /// input and surfaces the engine messages.
    /// </summary>
    public class FrmLeavePermissionEdit : Form
    {
        private TextBox _txtEmployee;
        private Label _lblEmployeeName;
        private DateTimePicker _dtpDate;
        private NumericUpDown _numHours;
        private TextBox _txtReason;
        private Button _btnSave;
        private Button _btnCancel;

        public FrmLeavePermissionEdit()
        {
            Theme.Apply(this);
            Text = "تسجيل إذن بالساعات";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(470, 300);
            Theme.ApplyMinimumSize(this);

            Label lblEmployee = new Label();
            Theme.StyleFieldLabel(lblEmployee);
            lblEmployee.Text = "الموظف *:";
            lblEmployee.Location = new Point(20, 22);
            lblEmployee.Size = new Size(130, 22);

            _txtEmployee = new TextBox();

            Theme.StyleInput(_txtEmployee);
            _txtEmployee.Location = new Point(155, 18);
            _txtEmployee.Size = new Size(280, 26);

            _lblEmployeeName = new Label();
            _lblEmployeeName.Location = new Point(155, 45);
            _lblEmployeeName.Size = new Size(280, 20);
            _lblEmployeeName.ForeColor = Theme.BodyTextColor;

            Label lblDate = new Label();
            Theme.StyleFieldLabel(lblDate);
            lblDate.Text = "تاريخ الإذن *:";
            lblDate.Location = new Point(20, 77);
            lblDate.Size = new Size(130, 22);

            _dtpDate = new DateTimePicker();
            _dtpDate.Format = DateTimePickerFormat.Short;
            _dtpDate.Location = new Point(155, 73);
            _dtpDate.Size = new Size(280, 26);
            _dtpDate.Value = DateTime.Now.Date;

            Label lblHours = new Label();
            Theme.StyleFieldLabel(lblHours);
            lblHours.Text = "المدة (ساعات) *:";
            lblHours.Location = new Point(20, 112);
            lblHours.Size = new Size(130, 22);

            _numHours = new NumericUpDown();
            _numHours.DecimalPlaces = 2;
            _numHours.Increment = 0.5m;
            _numHours.Minimum = 0.25m;
            _numHours.Maximum = 8m;
            _numHours.Value = 1m;
            _numHours.Location = new Point(155, 108);
            _numHours.Size = new Size(280, 26);

            Label lblHoursHint = new Label();
            lblHoursHint.Text = "الأصل ساعة إلى ساعتين وفق سياسة النظام — القيم خارج الحدود يرفضها المحرك.";
            lblHoursHint.Location = new Point(20, 138);
            lblHoursHint.Size = new Size(430, 20);
            lblHoursHint.ForeColor = Theme.BodyTextColor;

            Label lblReason = new Label();
            Theme.StyleFieldLabel(lblReason);
            lblReason.Text = "السبب:";
            lblReason.Location = new Point(20, 168);
            lblReason.Size = new Size(130, 22);

            _txtReason = new TextBox();

            Theme.StyleInput(_txtReason);
            _txtReason.Location = new Point(155, 164);
            _txtReason.Size = new Size(280, 60);
            _txtReason.Multiline = true;

            _btnSave = new Button();
            _btnSave.Text = "حفظ";
            _btnSave.Location = new Point(305, 245);
            _btnSave.Size = new Size(130, 34);
            _btnSave.Click += delegate { OnSaveClick(); };
            Theme.StylePrimaryButton(_btnSave);

            _btnCancel = new Button();
            _btnCancel.Text = "إلغاء";
            _btnCancel.Location = new Point(20, 245);
            _btnCancel.Size = new Size(130, 34);
            _btnCancel.DialogResult = DialogResult.Cancel;
            Theme.StyleSecondaryButton(_btnCancel);

            Controls.Add(lblEmployee);
            Controls.Add(_txtEmployee);
            Controls.Add(_lblEmployeeName);
            Controls.Add(lblDate);
            Controls.Add(_dtpDate);
            Controls.Add(lblHours);
            Controls.Add(_numHours);
            Controls.Add(lblHoursHint);
            Controls.Add(lblReason);
            Controls.Add(_txtReason);
            Controls.Add(_btnSave);
            Controls.Add(_btnCancel);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;
        }

        private void OnSaveClick()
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
                    Theme.ShowError("لم يتم العثور على الموظف — أدخل كودًا أو اسمًا صحيحًا.");
                    return;
                }
                _lblEmployeeName.Text = employee.FullNameAr + " (" + employee.EmployeeCode + ")";

                LeavePermission permission = new LeavePermission();
                permission.EmployeeId = employee.EmployeeId;
                permission.PermissionDate = _dtpDate.Value.Date;
                permission.Hours = _numHours.Value;
                permission.Reason = (_txtReason.Text ?? string.Empty).Trim();
                LeavePermissionBLL.Add(permission);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeavePermissionEdit.OnSaveClick");
                Theme.ShowError("حدث خطأ أثناء تسجيل الإذن.");
            }
        }
    }
}
