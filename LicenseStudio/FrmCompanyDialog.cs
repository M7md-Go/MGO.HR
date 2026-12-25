using System;
using System.Windows.Forms;

namespace LicenseStudio
{
    /// <summary>Add / edit a company (licensee) record.</summary>
    public class FrmCompanyDialog : Form
    {
        private readonly TextBox _txtName = new TextBox();
        private readonly TextBox _txtContact = new TextBox();
        private readonly TextBox _txtNotes = new TextBox();

        public string CompanyName
        {
            get { return _txtName.Text.Trim(); }
        }

        public string Contact
        {
            get { return _txtContact.Text.Trim(); }
        }

        public string Notes
        {
            get { return _txtNotes.Text.Trim(); }
        }

        public FrmCompanyDialog(string title, string name, string contact, string notes)
        {
            Text = title;
            ClientSize = new System.Drawing.Size(420, 220);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            RightToLeft = RightToLeft.Yes;
            Font = new System.Drawing.Font("Segoe UI", 9.75f);

            Label lblName = BuildLabel("\u0627\u0633\u0645 \u0627\u0644\u0634\u0631\u0643\u0629 (\u0627\u0644\u0645\u0631\u062e\u064e\u0651\u0635 \u0644\u0647) *:");
            lblName.SetBounds(20, 20, 380, 20);
            if (name != null)
            {
                _txtName.Text = name;
            }

            Label lblContact = BuildLabel("\u0628\u064a\u0627\u0646\u0627\u062a \u0627\u0644\u062a\u0648\u0627\u0635\u0644:");
            lblContact.SetBounds(20, 76, 380, 20);
            if (contact != null)
            {
                _txtContact.Text = contact;
            }

            Label lblNotes = BuildLabel("\u0645\u0644\u0627\u062d\u0638\u0627\u062a:");
            lblNotes.SetBounds(20, 132, 380, 20);
            if (notes != null)
            {
                _txtNotes.Text = notes;
            }

            _txtName.SetBounds(20, 42, 380, 26);
            _txtContact.SetBounds(20, 98, 380, 26);
            _txtNotes.SetBounds(20, 154, 380, 26);

            Button btnOk = new Button();
            btnOk.Text = "\u062d\u0641\u0638";
            btnOk.SetBounds(220, 184, 90, 30);
            btnOk.DialogResult = DialogResult.OK;
            btnOk.Click += delegate
            {
                if (_txtName.Text.Trim().Length == 0)
                {
                    MessageBox.Show("\u0627\u0633\u0645 \u0627\u0644\u0634\u0631\u0643\u0629 \u0625\u0644\u0632\u0627\u0645\u064a.", "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                }
            };

            Button btnCancel = new Button();
            btnCancel.Text = "\u0625\u0644\u063a\u0627\u0621";
            btnCancel.SetBounds(316, 184, 84, 30);
            btnCancel.DialogResult = DialogResult.Cancel;

            Controls.Add(lblName);
            Controls.Add(_txtName);
            Controls.Add(lblContact);
            Controls.Add(_txtContact);
            Controls.Add(lblNotes);
            Controls.Add(_txtNotes);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        private static Label BuildLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = false;
            return label;
        }
    }
}
