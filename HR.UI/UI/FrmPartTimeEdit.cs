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
    /// Part-time period dialog (rule 11.2): the work/salary/ordinary/casual
    /// ratios are entered per period and stored as fractions (65% = 0.65) -
    /// the entitlement engine consumes them through PartTimeBLL. The four
    /// ratios stay SEPARATE inputs (rule 11.2 separates work ratio, salary
    /// ratio and the two entitlement ratios); none of them is a constant.
    /// </summary>
    public class FrmPartTimeEdit : Form
    {
        private int? _periodId;
        private int? _employeeId;
        private string _employeeName;
        private DateTimePicker _dtpStart;
        private DateTimePicker _dtpEnd;
        private NumericUpDown _numWork;
        private NumericUpDown _numSalary;
        private NumericUpDown _numOrdinary;
        private NumericUpDown _numCasual;
        private TextBox _txtDecision;
        private TextBox _txtNotes;
        private Button _btnSave;
        private Button _btnCancel;

        public FrmPartTimeEdit(PartTimePeriod period, int? employeeId, string employeeName)
        {
            _periodId = period == null ? null : (int?)period.PeriodId;
            _employeeId = employeeId;
            _employeeName = employeeName;
            Theme.Apply(this);
            Text = period == null ? "إضافة فترة عمل بعض الوقت" : "تعديل فترة عمل بعض الوقت";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(490, 520);
            Theme.ApplyMinimumSize(this);

            Label lblEmployee = new Label();
            Theme.StyleFieldLabel(lblEmployee);
            lblEmployee.Text = "الموظف:";
            lblEmployee.Location = new Point(20, 22);
            lblEmployee.Size = new Size(160, 22);

            Label lblEmployeeName = new Label();
            lblEmployeeName.Text = _employeeName ?? "";
            lblEmployeeName.Location = new Point(185, 22);
            lblEmployeeName.Size = new Size(285, 22);
            lblEmployeeName.ForeColor = Theme.BodyTextColor;

            Label lblStart = new Label();
            Theme.StyleFieldLabel(lblStart);
            lblStart.Text = "تاريخ البداية *:";
            lblStart.Location = new Point(20, 58);
            lblStart.Size = new Size(160, 22);

            _dtpStart = new DateTimePicker();
            _dtpStart.Format = DateTimePickerFormat.Short;
            _dtpStart.Location = new Point(185, 54);
            _dtpStart.Size = new Size(285, 26);

            Label lblEnd = new Label();
            Theme.StyleFieldLabel(lblEnd);
            lblEnd.Text = "تاريخ النهاية *:";
            lblEnd.Location = new Point(20, 92);
            lblEnd.Size = new Size(160, 22);

            _dtpEnd = new DateTimePicker();
            _dtpEnd.Format = DateTimePickerFormat.Short;
            _dtpEnd.Location = new Point(185, 88);
            _dtpEnd.Size = new Size(285, 26);

            // rule 11.2: work ratio, salary ratio, ordinary entitlement ratio
            // and casual entitlement ratio are four INDEPENDENT percentages
            _numWork = RatioInput("نسبة وقت العمل % *:", 125, "نسبة الدوام الفعلي خلال الفترة، مثال 65 = 65%.");
            _numSalary = RatioInput("نسبة الأجر %:", 180, "نسبة الأجر مستقلة عن نسبة الاستحقاق (قاعدة 11.2).");
            _numOrdinary = RatioInput("استحقاق الاعتيادية %:", 235, "تدخل في حساب الاستحقاق السنوي عبر المحرك (قاعدة 11.3).");
            _numCasual = RatioInput("استحقاق العارضة %:", 290, null);

            Label lblDecision = new Label();
            Theme.StyleFieldLabel(lblDecision);
            lblDecision.Text = "رقم القرار:";
            lblDecision.Location = new Point(20, 345);
            lblDecision.Size = new Size(160, 22);

            _txtDecision = new TextBox();

            Theme.StyleInput(_txtDecision);
            _txtDecision.Location = new Point(185, 341);
            _txtDecision.Size = new Size(285, 26);

            Label lblNotes = new Label();
            Theme.StyleFieldLabel(lblNotes);
            lblNotes.Text = "ملاحظات:";
            lblNotes.Location = new Point(20, 382);
            lblNotes.Size = new Size(160, 22);

            _txtNotes = new TextBox();

            Theme.StyleInput(_txtNotes);
            _txtNotes.Location = new Point(185, 378);
            _txtNotes.Size = new Size(285, 55);
            _txtNotes.Multiline = true;

            _btnSave = new Button();
            _btnSave.Text = "حفظ";
            _btnSave.Location = new Point(325, 460);
            _btnSave.Size = new Size(145, 34);
            _btnSave.Click += delegate { OnSaveClick(); };
            Theme.StylePrimaryButton(_btnSave);

            _btnCancel = new Button();
            _btnCancel.Text = "إلغاء";
            _btnCancel.Location = new Point(20, 460);
            _btnCancel.Size = new Size(145, 34);
            _btnCancel.DialogResult = DialogResult.Cancel;
            Theme.StyleSecondaryButton(_btnCancel);

            Controls.Add(lblEmployee);
            Controls.Add(lblEmployeeName);
            Controls.Add(lblStart);
            Controls.Add(_dtpStart);
            Controls.Add(lblEnd);
            Controls.Add(_dtpEnd);
            Controls.Add(lblDecision);
            Controls.Add(_txtDecision);
            Controls.Add(lblNotes);
            Controls.Add(_txtNotes);
            Controls.Add(_btnSave);
            Controls.Add(_btnCancel);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;

            if (period != null)
            {
                _dtpStart.Value = period.StartDate ?? DateTime.Now.Date;
                _dtpEnd.Value = period.EndDate ?? DateTime.Now.Date;
                _numWork.Value = PercentValue(period.WorkRatio);
                _numSalary.Value = PercentValue(period.SalaryRatio);
                _numOrdinary.Value = PercentValue(period.OrdinaryRatio);
                _numCasual.Value = PercentValue(period.CasualRatio);
                _txtDecision.Text = period.DecisionNo ?? "";
                _txtNotes.Text = period.Notes ?? "";
            }
            else
            {
                _dtpStart.Value = DateTime.Now.Date;
                _dtpEnd.Value = DateTime.Now.Date;
            }
        }

        /// <summary>Builds one percentage row: caption label, the
        /// NumericUpDown input, and an optional hint line under it
        /// (rule 11.2 wording). Returns the input so the caller keeps the
        /// value; the controls are added to the form immediately.</summary>
        private NumericUpDown RatioInput(string header, int top, string hint)
        {
            Label label = new Label();
            label.Text = header;
            label.Location = new Point(20, top + 4);
            label.Size = new Size(160, 22);
            Theme.StyleFieldLabel(label);

            NumericUpDown input = new NumericUpDown();
            input.DecimalPlaces = 2;
            input.Increment = 5m;
            input.Minimum = 0m;
            input.Maximum = 100m;
            input.Value = 65m;
            input.Location = new Point(185, top);
            input.Size = new Size(285, 26);

            Controls.Add(label);
            Controls.Add(input);

            if (!string.IsNullOrEmpty(hint))
            {
                Label hintLabel = new Label();
                hintLabel.Text = hint;
                hintLabel.Location = new Point(185, top + 27);
                hintLabel.Size = new Size(285, 18);
                hintLabel.ForeColor = Theme.BodyTextColor;
                Controls.Add(hintLabel);
            }
            return input;
        }

        /// <summary>Stored fraction (0.65) to input percent (65): null keeps
        /// the engine default of 100% (PartTimeBLL treats a missing ratio as
        /// 1m) so the dialog never lies about what the engine will apply.</summary>
        private decimal PercentValue(decimal? ratio)
        {
            if (ratio == null)
            {
                return 100m;
            }
            decimal percent = decimal.Round(ratio.Value * 100m, 2);
            if (percent < _numWork.Minimum)
            {
                return _numWork.Minimum;
            }
            if (percent > _numWork.Maximum)
            {
                return _numWork.Maximum;
            }
            return percent;
        }

        /// <summary>Input percent (65) back to the stored fraction (0.65).</summary>
        private static decimal ToFraction(NumericUpDown input)
        {
            return decimal.Round(input.Value / 100m, 4);
        }

        private void OnSaveClick()
        {
            if (_employeeId == null)
            {
                Theme.ShowError("حدد الموظف أولًا من شاشة فترات العمل بعض الوقت.");
                return;
            }
            if (_dtpEnd.Value.Date < _dtpStart.Value.Date)
            {
                Theme.ShowError("تاريخ النهاية يجب أن يكون في نفس يوم البداية أو بعده.");
                return;
            }
            PartTimePeriod period = new PartTimePeriod();
            period.EmployeeId = _employeeId.Value;
            period.StartDate = _dtpStart.Value.Date;
            period.EndDate = _dtpEnd.Value.Date;
            period.WorkRatio = ToFraction(_numWork);
            period.SalaryRatio = ToFraction(_numSalary);
            period.OrdinaryRatio = ToFraction(_numOrdinary);
            period.CasualRatio = ToFraction(_numCasual);
            period.DecisionNo = string.IsNullOrWhiteSpace(_txtDecision.Text) ? null : _txtDecision.Text.Trim();
            period.Notes = string.IsNullOrWhiteSpace(_txtNotes.Text) ? null : _txtNotes.Text.Trim();
            try
            {
                if (_periodId == null)
                {
                    PartTimeBLL.Add(period); // overlap guard lives in the BLL (rule 11.4)
                }
                else
                {
                    PartTimeBLL.Update(_periodId.Value, period);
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
                Logger.LogError(unexpected, "FrmPartTimeEdit.OnSaveClick");
                Theme.ShowError("حدث خطأ أثناء حفظ فترة العمل بعض الوقت.");
            }
        }
    }
}
