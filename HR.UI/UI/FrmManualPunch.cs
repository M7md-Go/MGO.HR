using System;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// Manual punch entry dialog (approved admin decision): resolves the
    /// employee, picks the moment and direction, and stores the punch through
    /// FingerprintBLL.AddManualLog (SourceFile = MANUAL, audited). The engine
    /// counts it like any other punch; the manual marker keeps the source
    /// visible in the raw-log screen.
    /// </summary>
    public class FrmManualPunch : Form
    {
        private readonly Action _onSaved;
        private readonly TextBox _txtEmployee;
        private readonly DateTimePicker _dtpDate;
        private readonly DateTimePicker _dtpTime;
        private readonly ComboBox _cboFlag;
        private readonly TextBox _txtReason;

        public FrmManualPunch(Action onSaved)
        {
            _onSaved = onSaved;
            Theme.Apply(this);
            Text = "إدخال بصمة يدويًا";
            ClientSize = new Size(440, 270);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;

            Label lblEmployee = new Label();
            lblEmployee.Text = "الموظف (رقم الموظف أو الاسم):";
            lblEmployee.AutoSize = true;
            lblEmployee.Location = new Point(20, 18);

            _txtEmployee = new TextBox();
            _txtEmployee.Location = new Point(20, 40);
            _txtEmployee.Size = new Size(400, 23);

            Label lblDate = new Label();
            lblDate.Text = "تاريخ البصمة:";
            lblDate.AutoSize = true;
            lblDate.Location = new Point(20, 72);

            _dtpDate = new DateTimePicker();
            _dtpDate.Format = DateTimePickerFormat.Short;
            _dtpDate.Width = 150;
            _dtpDate.Location = new Point(20, 94);

            Label lblTime = new Label();
            lblTime.Text = "الوقت:";
            lblTime.AutoSize = true;
            lblTime.Location = new Point(190, 96);

            _dtpTime = new DateTimePicker();
            _dtpTime.Format = DateTimePickerFormat.Custom;
            _dtpTime.CustomFormat = "HH:mm";
            _dtpTime.ShowUpDown = true;
            _dtpTime.Width = 80;
            _dtpTime.Location = new Point(240, 92);

            Label lblFlag = new Label();
            lblFlag.Text = "النوع:";
            lblFlag.AutoSize = true;
            lblFlag.Location = new Point(20, 126);

            _cboFlag = new ComboBox();
            _cboFlag.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboFlag.Items.Add("دخول");
            _cboFlag.Items.Add("خروج");
            _cboFlag.SelectedIndex = 0;
            _cboFlag.Width = 120;
            _cboFlag.Location = new Point(20, 148);

            Label lblReason = new Label();
            lblReason.Text = "السبب (إلزامي — يُسجَّل في سجل التدقيق):";
            lblReason.AutoSize = true;
            lblReason.Location = new Point(20, 180);

            _txtReason = new TextBox();
            _txtReason.Location = new Point(20, 202);
            _txtReason.Size = new Size(400, 23);
            _txtReason.MaxLength = 200;

            Label lblNote = new Label();
            lblNote.Text = "تُحفظ البصمة موسومة (إدخال يدوي) وتُحتسب في محرك الحضور مثل أي بصمة — الإدخال محدود بعدد أيام إلى الخلف من الإعدادات.";
            lblNote.AutoSize = true;
            lblNote.ForeColor = Theme.BodyTextColor;
            lblNote.Location = new Point(20, 234);

            Button btnOk = new Button();
            btnOk.Text = "إدخال";
            btnOk.Width = 90;
            btnOk.Location = new Point(330, 240);
            btnOk.Font = Theme.Font(9f);
            btnOk.Click += delegate { OnSaveClick(); };
            Theme.StylePrimaryButton(btnOk);

            Button btnCancel = new Button();
            btnCancel.Text = "إلغاء";
            btnCancel.Width = 90;
            btnCancel.Location = new Point(230, 240);
            btnCancel.DialogResult = DialogResult.Cancel;
            Theme.StyleSecondaryButton(btnCancel);

            Controls.Add(lblEmployee);
            Controls.Add(_txtEmployee);
            Controls.Add(lblDate);
            Controls.Add(_dtpDate);
            Controls.Add(lblTime);
            Controls.Add(_dtpTime);
            Controls.Add(lblFlag);
            Controls.Add(_cboFlag);
            Controls.Add(lblReason);
            Controls.Add(_txtReason);
            Controls.Add(lblNote);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            CancelButton = btnCancel;
            AcceptButton = btnOk;
        }

        private void OnSaveClick()
        {
            try
            {
                string resolveError;
                Employee employee = EmployeeResolve.FromText(_txtEmployee.Text, out resolveError);
                if (employee == null)
                {
                    Theme.ShowError(resolveError ?? "أدخل رقم الموظف أو الاسم.");
                    return;
                }
                DateTime logTime = _dtpDate.Value.Date.Add(_dtpTime.Value.TimeOfDay);
                int inOutFlag = _cboFlag.SelectedIndex;
                FingerprintBLL.AddManualLog(employee.EmployeeId, logTime, inOutFlag, _txtReason.Text);
                Theme.ShowInfo("تم إدخال البصمة يدويًا للموظف " + employee.FullNameAr +
                    "\n" + (inOutFlag == 0 ? "دخول" : "خروج") + " — " + logTime.ToString("yyyy-MM-dd HH:mm") +
                    "\nأعد احتساب الفترة من محرك الحضور لتحديث النتائج.");
                if (_onSaved != null)
                {
                    _onSaved();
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
                Logger.LogError(unexpected, "FrmManualPunch.OnSaveClick");
                Theme.ShowError("حدث خطأ أثناء إدخال البصمة اليدوية.");
            }
        }
    }
}
