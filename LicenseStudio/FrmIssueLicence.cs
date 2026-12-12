using System;
using System.Windows.Forms;

namespace LicenseStudio
{
    /// <summary>
    /// Issue / renewal dialog: pick the subscription plan (fixed durations,
    /// unlimited or a custom month count), optionally bind a machine code,
    /// and see the computed expiry before signing. The caller supplies the
    /// base date (today for a new subscription; the still-running active
    /// expiry for a renewal so no subscription days are lost).
    /// </summary>
    public class FrmIssueLicence : Form
    {
        private readonly ComboBox _cboPlan = new ComboBox();
        private readonly NumericUpDown _numMonths = new NumericUpDown();
        private readonly TextBox _txtMachineCode = new TextBox();
        private readonly TextBox _txtNotes = new TextBox();
        private readonly Label _lblPreview = new Label();
        private readonly DateTime _baseDate;

        public int? SelectedMonths { get; private set; }
        public string PlanName { get; private set; }
        public string MachineCode
        {
            get { return _txtMachineCode.Text.Trim(); }
        }
        public string Notes
        {
            get { return _txtNotes.Text.Trim(); }
        }
        public DateTime? PreviewExpiry { get; private set; }

        public FrmIssueLicence(string companyName, DateTime baseDate, bool isRenewal, string previousPlanName)
        {
            _baseDate = baseDate;
            Text = isRenewal ? "\u062a\u062c\u062f\u064a\u062f \u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643" : "\u0625\u0635\u062f\u0627\u0631 \u062a\u0631\u062e\u064a\u0635 \u062c\u062f\u064a\u062f";
            ClientSize = new System.Drawing.Size(460, 340);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            RightToLeft = RightToLeft.Yes;
            Font = new System.Drawing.Font("Segoe UI", 9.75f);

            Label lblCompany = new Label();
            lblCompany.Text = "\u0627\u0644\u0634\u0631\u0643\u0629: " + companyName;
            lblCompany.SetBounds(20, 18, 420, 22);
            lblCompany.ForeColor = System.Drawing.Color.FromArgb(43, 87, 154);
            lblCompany.Font = new System.Drawing.Font("Segoe UI", 10.5f, System.Drawing.FontStyle.Bold);

            Label lblBase = new Label();
            lblBase.Text = isRenewal
                ? "\u0628\u062f\u0627\u064a\u0629 \u0627\u0644\u062a\u062c\u062f\u064a\u062f \u062a\u062d\u0633\u0628 \u0645\u0646 \u0646\u0647\u0627\u064a\u0629 \u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643 \u0627\u0644\u0646\u0634\u0637 (" + baseDate.ToString("yyyy-MM-dd") + ") \u2014 \u0644\u0627 \u064a\u0641\u0642\u062f \u0623\u064a \u064a\u0648\u0645"
                    + (string.IsNullOrEmpty(previousPlanName) ? "" : " \u2014 \u0627\u0644\u062e\u0637\u0629 \u0627\u0644\u0633\u0627\u0628\u0642\u0629: " + previousPlanName)
                : "\u0628\u062f\u0627\u064a\u0629 \u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643: " + baseDate.ToString("yyyy-MM-dd");
            lblBase.SetBounds(20, 42, 420, 20);
            lblBase.ForeColor = System.Drawing.Color.FromArgb(110, 120, 140);

            Label lblPlan = new Label();
            lblPlan.Text = "\u062e\u0637\u0629 \u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643:";
            lblPlan.SetBounds(20, 72, 420, 20);
            _cboPlan.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboPlan.SetBounds(20, 94, 300, 26);
            for (int i = 0; i < SubscriptionPlan.Standard.Length; i++)
            {
                _cboPlan.Items.Add(SubscriptionPlan.Standard[i].Name);
            }
            _cboPlan.Items.Add("\u0645\u062e\u0635\u0651\u0635 (\u0639\u062f\u062f \u0623\u0634\u0647\u0631)\u2026");
            _cboPlan.SelectedIndex = 3; // \u0633\u0646\u0629 \u0643\u0627\u0645\u0644\u0629 default

            Label lblMonths = new Label();
            lblMonths.Text = "\u0639\u062f\u062f \u0627\u0644\u0623\u0634\u0647\u0631 (1-120):";
            lblMonths.SetBounds(20, 130, 160, 20);
            _numMonths.Minimum = 1;
            _numMonths.Maximum = 120;
            _numMonths.Value = 12;
            _numMonths.SetBounds(185, 127, 90, 26);
            _numMonths.Enabled = false;

            Label lblMachine = new Label();
            lblMachine.Text = "\u0631\u0645\u0632 \u0627\u0644\u062c\u0647\u0627\u0632 (\u0641\u0627\u0631\u063a = \u064a\u0639\u0645\u0644 \u0639\u0644\u0649 \u0623\u064a \u062c\u0647\u0627\u0632):";
            lblMachine.SetBounds(20, 164, 420, 20);
            _txtMachineCode.SetBounds(20, 186, 300, 26);

            Label lblNotes = new Label();
            lblNotes.Text = "\u0645\u0644\u0627\u062d\u0638\u0627\u062a (\u062a\u064f\u0632\u0645\u064e\u0651\u0646 \u0641\u064a \u0627\u0644\u062a\u0631\u062e\u064a\u0635):";
            lblNotes.SetBounds(20, 220, 420, 20);
            _txtNotes.SetBounds(20, 242, 300, 26);

            _lblPreview.SetBounds(20, 274, 420, 20);
            _lblPreview.ForeColor = System.Drawing.Color.FromArgb(30, 120, 60);

            Button btnOk = new Button();
            btnOk.Text = "\u062a\u0648\u0642\u064a\u0639 \u0648\u0625\u0635\u062f\u0627\u0631";
            btnOk.SetBounds(230, 300, 110, 30);
            btnOk.DialogResult = DialogResult.OK;

            Button btnCancel = new Button();
            btnCancel.Text = "\u0625\u0644\u063a\u0627\u0621";
            btnCancel.SetBounds(346, 300, 84, 30);
            btnCancel.DialogResult = DialogResult.Cancel;

            _cboPlan.SelectedIndexChanged += delegate
            {
                // the months field is only meaningful for the custom plan - its
                // enabled state must follow the selection at every change, not
                // just once when the form is shown
                _numMonths.Enabled = _cboPlan.SelectedIndex == SubscriptionPlan.Standard.Length;
                UpdatePreview();
            };
            _numMonths.ValueChanged += delegate { UpdatePreview(); };
            UpdatePreview();

            Controls.Add(lblCompany);
            Controls.Add(lblBase);
            Controls.Add(lblPlan);
            Controls.Add(_cboPlan);
            Controls.Add(lblMonths);
            Controls.Add(_numMonths);
            Controls.Add(lblMachine);
            Controls.Add(_txtMachineCode);
            Controls.Add(lblNotes);
            Controls.Add(_txtNotes);
            Controls.Add(_lblPreview);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        private void UpdatePreview()
        {
            int? months = ResolveMonths();
            DateTime? expiry = SubscriptionPlan.ComputeExpiry(_baseDate, months);
            PreviewExpiry = expiry;
            SelectedMonths = months;
            PlanName = _cboPlan.SelectedIndex >= 0 && _cboPlan.SelectedIndex < SubscriptionPlan.Standard.Length
                ? SubscriptionPlan.Standard[_cboPlan.SelectedIndex].Name
                : "\u0645\u062e\u0635\u0651\u0635";
            if (expiry == null)
            {
                _lblPreview.Text = "\u062a\u0646\u062a\u0647\u064a \u0641\u064a: \u063a\u064a\u0631 \u0645\u062d\u062f\u0648\u062f";
            }
            else
            {
                int? days = SubscriptionPlan.DaysRemaining(DateTime.Now.Date, expiry);
                _lblPreview.Text = "\u062a\u0646\u062a\u0647\u064a \u0641\u064a: " + expiry.Value.ToString("yyyy-MM-dd")
                    + " (" + (days == null ? "?" : days.Value.ToString()) + " \u064a\u0648\u0645 \u0645\u0646 \u0627\u0644\u064a\u0648\u0645)";
            }
        }

        private int? ResolveMonths()
        {
            int index = _cboPlan.SelectedIndex;
            if (index < 0)
            {
                return 12;
            }
            if (index < SubscriptionPlan.Standard.Length)
            {
                return SubscriptionPlan.Standard[index].Months;
            }
            return (int)_numMonths.Value;
        }
    }
}
