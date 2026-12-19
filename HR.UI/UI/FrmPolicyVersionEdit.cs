using System;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// Issue-a-policy-version dialog (master-prompt section 22.1): a required
    /// version code, an OPTIONAL effective date (unchecked = takes effect
    /// immediately) and notes. The caller serializes the policy text through
    /// LeavePolicyStore.SaveVersion which re-checks "Leaves.Policy".
    /// </summary>
    public class FrmPolicyVersionEdit : Form
    {
        private TextBox _txtCode;
        private DateTimePicker _dtpEffective;
        private TextBox _txtNotes;

        public FrmPolicyVersionEdit()
        {
            Theme.Apply(this);
            Text = "إصدار نسخة سياسة";
            ClientSize = new Size(460, 300);
            Theme.ApplyMinimumSize(this);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            Label lblCode = new Label();
            Theme.StyleFieldLabel(lblCode);
            lblCode.Text = "رمز الإصدار:";
            lblCode.Location = new Point(370, 20);
            lblCode.AutoSize = true;

            _txtCode = new TextBox();

            Theme.StyleInput(_txtCode);
            _txtCode.Location = new Point(60, 17);
            _txtCode.Width = 290;

            Label lblEffective = new Label();
            Theme.StyleFieldLabel(lblEffective);
            lblEffective.Text = "سريان من (اختياري):";
            lblEffective.Location = new Point(370, 60);
            lblEffective.AutoSize = true;

            _dtpEffective = new DateTimePicker();
            _dtpEffective.Format = DateTimePickerFormat.Short;
            _dtpEffective.ShowCheckBox = true;
            _dtpEffective.Checked = false;
            _dtpEffective.Location = new Point(230, 57);
            _dtpEffective.Width = 120;

            Label lblNotes = new Label();
            Theme.StyleFieldLabel(lblNotes);
            lblNotes.Text = "ملاحظات:";
            lblNotes.Location = new Point(370, 100);
            lblNotes.AutoSize = true;

            _txtNotes = new TextBox();

            Theme.StyleInput(_txtNotes);
            _txtNotes.Multiline = true;
            _txtNotes.ScrollBars = ScrollBars.Vertical;
            _txtNotes.Location = new Point(30, 97);
            _txtNotes.Size = new Size(320, 120);

            Button btnSave = new Button();
            btnSave.Text = "إصدار";
            btnSave.Width = 100;
            btnSave.Location = new Point(240, 240);
            btnSave.Click += delegate { OnSaveClick(); };
            Theme.StylePrimaryButton(btnSave);

            Button btnCancel = new Button();
            btnCancel.Text = "إلغاء";
            btnCancel.Width = 100;
            btnCancel.Location = new Point(120, 240);
            Theme.StyleSecondaryButton(btnCancel);

            AcceptButton = btnSave;
            CancelButton = btnCancel;

            Controls.Add(lblCode);
            Controls.Add(_txtCode);
            Controls.Add(lblEffective);
            Controls.Add(_dtpEffective);
            Controls.Add(lblNotes);
            Controls.Add(_txtNotes);
            Controls.Add(btnSave);
            Controls.Add(btnCancel);
        }

        private void OnSaveClick()
        {
            if (string.IsNullOrEmpty(_txtCode.Text.Trim()))
            {
                Theme.ShowError("أدخل رمز الإصدار.");
                _txtCode.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>Validated version code (non-empty).</summary>
        public string VersionCode
        {
            get { return _txtCode.Text.Trim(); }
        }

        /// <summary>Null when the checkbox is cleared = takes effect immediately.</summary>
        public DateTime? EffectiveFrom
        {
            get { return _dtpEffective.Checked ? (DateTime?)_dtpEffective.Value.Date : null; }
        }

        public string Notes
        {
            get { return _txtNotes.Text.Trim(); }
        }
    }
}
