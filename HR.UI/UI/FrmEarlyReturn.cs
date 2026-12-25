using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// Early-return dialog (master-prompt rule 15): registers an actual
    /// return date inside the window of a POSTED leave, then optionally
    /// approves it. Registering has NO balance effect (rule 15/28.19 - the
    /// remaining days come back only through the approved settlement, which
    /// writes the ReturnAdjustment ledger row idempotently inside
    /// EarlyReturnBLL).
    /// </summary>
    public class FrmEarlyReturn : Form
    {
        private readonly LeaveRequestView _request;
        private DateTimePicker _dtpReturn;
        private TextBox _txtReason;
        private TextBox _txtNotes;
        private Button _btnSave;
        private Button _btnCancel;

        public FrmEarlyReturn(LeaveRequestView request)
        {
            _request = request;
            Theme.Apply(this);
            Text = "العودة المبكرة وقطع الإجازة";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(490, 400);
            Theme.ApplyMinimumSize(this);

            Label lblInfo = new Label();
            lblInfo.Text = "الموظف: " + (request.EmployeeName ?? "") +
                "\nنوع الإجازة: " + (request.TypeName ?? "") +
                "\nفترة الإجازة المُرحَّلة: " + FormatDate(request.StartDate) + "  حتى  " + FormatDate(request.EndDate) +
                "\nالأيام المُرحَّلة (المخصومة): " + (request.DaysCount == null ? "-" : request.DaysCount.Value.ToString("0.##"));
            lblInfo.Location = new Point(20, 18);
            lblInfo.Size = new Size(450, 80);
            lblInfo.ForeColor = Theme.BodyTextColor;

            Label lblReturn = new Label();
            lblReturn.Text = "تاريخ العودة الفعلي *:";
            lblReturn.Location = new Point(20, 110);
            lblReturn.Size = new Size(160, 22);

            _dtpReturn = new DateTimePicker();
            _dtpReturn.Format = DateTimePickerFormat.Short;
            _dtpReturn.Location = new Point(185, 106);
            _dtpReturn.Size = new Size(285, 26);
            // the return date must fall INSIDE the posted leave window (rule 15)
            if (request.StartDate != null)
            {
                _dtpReturn.MinDate = request.StartDate.Value.Date;
                _dtpReturn.Value = request.StartDate.Value.Date;
            }
            if (request.EndDate != null)
            {
                _dtpReturn.MaxDate = request.EndDate.Value.Date;
            }

            Label lblReason = new Label();
            lblReason.Text = "سبب العودة *:";
            lblReason.Location = new Point(20, 150);
            lblReason.Size = new Size(160, 22);

            _txtReason = new TextBox();
            _txtReason.Location = new Point(185, 146);
            _txtReason.Size = new Size(285, 60);
            _txtReason.Multiline = true;

            Label lblNotes = new Label();
            lblNotes.Text = "ملاحظات:";
            lblNotes.Location = new Point(20, 222);
            lblNotes.Size = new Size(160, 22);

            _txtNotes = new TextBox();
            _txtNotes.Location = new Point(185, 218);
            _txtNotes.Size = new Size(285, 60);
            _txtNotes.Multiline = true;

            Label lblHint = new Label();
            lblHint.Text = "تسجيل العودة لا يعدل الرصيد — التسوية تتم عند الاعتماد عبر دفتر الحركات.";
            lblHint.Location = new Point(20, 288);
            lblHint.Size = new Size(450, 20);
            lblHint.ForeColor = Theme.BodyTextColor;

            _btnSave = new Button();
            _btnSave.Text = "تسجيل";
            _btnSave.Location = new Point(325, 330);
            _btnSave.Size = new Size(145, 34);
            _btnSave.Click += delegate { OnSaveClick(); };
            Theme.StyleSuccessButton(_btnSave);

            _btnCancel = new Button();
            _btnCancel.Text = "إلغاء";
            _btnCancel.Location = new Point(20, 330);
            _btnCancel.Size = new Size(145, 34);
            _btnCancel.DialogResult = DialogResult.Cancel;
            Theme.StyleSecondaryButton(_btnCancel);

            Controls.Add(lblInfo);
            Controls.Add(lblReturn);
            Controls.Add(_dtpReturn);
            Controls.Add(lblReason);
            Controls.Add(_txtReason);
            Controls.Add(lblNotes);
            Controls.Add(_txtNotes);
            Controls.Add(lblHint);
            Controls.Add(_btnSave);
            Controls.Add(_btnCancel);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;
        }

        private static string FormatDate(DateTime? value)
        {
            if (value == null)
            {
                return "-";
            }
            return value.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private void OnSaveClick()
        {
            if (_dtpReturn.Value.Date < _dtpReturn.MinDate || _dtpReturn.Value.Date > _dtpReturn.MaxDate)
            {
                Theme.ShowError("تاريخ العودة الفعلي يجب أن يكون داخل فترة الإجازة المُرحَّلة.");
                return;
            }
            if (string.IsNullOrWhiteSpace(_txtReason.Text))
            {
                Theme.ShowError("أدخل سبب العودة المبكرة.");
                return;
            }
            try
            {
                // rule 15: register WITHOUT any balance effect first
                int returnId = EarlyReturnBLL.Register(_request.LeaveId, _dtpReturn.Value.Date,
                    _txtReason.Text.Trim(),
                    string.IsNullOrWhiteSpace(_txtNotes.Text) ? null : _txtNotes.Text.Trim());
                if (Theme.Confirm("تم تسجيل العودة المبكرة.\nاعتماد العودة الآن وتسوية الرصيد (إعادة الأيام المتبقية عبر دفتر الحركات)؟"))
                {
                    EarlyReturnBLL.Approve(returnId);
                    Theme.ShowInfo("تم اعتماد العودة المبكرة وتسجيل التسوية في دفتر الحركات.");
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
                Logger.LogError(unexpected, "FrmEarlyReturn.OnSaveClick");
                Theme.ShowError("حدث خطأ أثناء تسجيل العودة المبكرة.");
            }
        }
    }
}
