using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>Modal add/edit form for one rotation template: a name plus an
    /// ordered list of (shift code, day count) slots. Codes follow the shifts
    /// catalogue (or DEF = default fill, REST = rest). The count is APPLIED by
    /// the rotation engine (ENT2 decision closing SC5b2).</summary>
    public class FrmRotationTemplateEdit : Form
    {
        private readonly int? _templateId;
        private readonly TextBox _txtName;
        private readonly TextBox _txtNotes;
        private readonly DataGridView _gridItems;

        public FrmRotationTemplateEdit(int? templateId)
        {
            _templateId = templateId;
            Theme.Apply(this);
            Text = templateId == null ? "\u0642\u0627\u0644\u0628 \u062f\u0648\u0631\u064a \u062c\u062f\u064a\u062f" : "\u062a\u0639\u062f\u064a\u0644 \u0627\u0644\u0642\u0627\u0644\u0628 \u0627\u0644\u062f\u0648\u0631\u064a";
            ClientSize = new Size(560, 480);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;

            Label lblName = new Label();
            Theme.StyleFieldLabel(lblName);
            lblName.Text = "\u0627\u0633\u0645 \u0627\u0644\u0642\u0627\u0644\u0628 (\u062d\u062a\u0649 60 \u062d\u0631\u0641\u064b\u0627\u060c \u0641\u0631\u064a\u062f) \u2014 \u064a\u0638\u0647\u0631 \u0641\u064a \u0627\u0644\u062c\u062f\u0648\u0644 \u0627\u0644\u0634\u0647\u0631\u064a:";
            lblName.AutoSize = true;
            lblName.Location = new Point(20, 18);

            _txtName = new TextBox();

            Theme.StyleInput(_txtName);
            _txtName.Location = new Point(20, 40);
            _txtName.Size = new Size(520, 23);
            _txtName.MaxLength = 60;

            Label lblItems = new Label();
            Theme.StyleFieldLabel(lblItems);
            lblItems.Text = "\u0623\u0633\u0637\u0631 \u0627\u0644\u062a\u0646\u0627\u0648\u0628 \u0628\u0627\u0644\u062a\u0631\u062a\u064a\u0628 \u2014 \u0631\u0645\u0632 \u0627\u0644\u0648\u0631\u062f\u064a\u0629 (DEF = \u0627\u0644\u0648\u0631\u062f\u064a\u0629 \u0627\u0644\u0627\u0641\u062a\u0631\u0627\u0636\u064a\u0629\u060c REST = \u0631\u0627\u062d\u0629) \u0648\u0639\u062f\u062f \u0627\u0644\u0623\u064a\u0627\u0645 \u0627\u0644\u0645\u062a\u062a\u0627\u0628\u0639\u0629:";
            lblItems.AutoSize = true;
            lblItems.Location = new Point(20, 74);

            _gridItems = new DataGridView();
            _gridItems.Location = new Point(20, 96);
            _gridItems.Size = new Size(520, 260);
            _gridItems.AllowUserToAddRows = true;
            _gridItems.AllowUserToDeleteRows = false;
            _gridItems.RowHeadersVisible = false;
            _gridItems.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            DataGridViewTextBoxColumn colCode = new DataGridViewTextBoxColumn();
            colCode.Name = "Code";
            colCode.HeaderText = "\u0631\u0645\u0632 \u0627\u0644\u0648\u0631\u062f\u064a\u0629";
            colCode.FillWeight = 50;
            colCode.MaxInputLength = 20;
            colCode.SortMode = DataGridViewColumnSortMode.NotSortable;
            _gridItems.Columns.Add(colCode);

            DataGridViewTextBoxColumn colDays = new DataGridViewTextBoxColumn();
            colDays.Name = "Days";
            colDays.HeaderText = "\u0639\u062f\u062f \u0627\u0644\u0623\u064a\u0627\u0645";
            colDays.FillWeight = 50;
            colDays.MaxInputLength = 3;
            colDays.SortMode = DataGridViewColumnSortMode.NotSortable;
            _gridItems.Columns.Add(colDays);

            Button btnAddRow = new Button();
            btnAddRow.Text = "\u0625\u0636\u0627\u0641\u0629 \u0635\u0641";
            btnAddRow.Width = 110;
            btnAddRow.Location = new Point(430, 362);
            btnAddRow.Click += delegate { _gridItems.Rows.Add(); };
            Theme.StyleSecondaryButton(btnAddRow);

            Button btnRemoveRow = new Button();
            btnRemoveRow.Text = "\u062d\u0630\u0641 \u0627\u0644\u0635\u0641 \u0627\u0644\u0645\u062d\u062f\u062f";
            btnRemoveRow.Width = 130;
            btnRemoveRow.Location = new Point(290, 362);
            btnRemoveRow.Click += delegate
            {
                if (_gridItems.CurrentRow != null && !_gridItems.CurrentRow.IsNewRow)
                {
                    _gridItems.Rows.Remove(_gridItems.CurrentRow);
                }
            };
            Theme.StyleDangerButton(btnRemoveRow);

            Label lblNotes = new Label();
            Theme.StyleFieldLabel(lblNotes);
            lblNotes.Text = "\u0645\u0644\u0627\u062d\u0638\u0627\u062a:";
            lblNotes.AutoSize = true;
            lblNotes.Location = new Point(20, 368);

            _txtNotes = new TextBox();

            Theme.StyleInput(_txtNotes);
            _txtNotes.Location = new Point(20, 390);
            _txtNotes.Size = new Size(520, 24);
            _txtNotes.MaxLength = 300;

            Button btnOk = new Button();
            btnOk.Text = "\u062d\u0641\u0638";
            btnOk.Width = 90;
            btnOk.Location = new Point(450, 430);
            btnOk.Font = Theme.Font(9f);
            btnOk.Click += delegate { OnSaveClick(); };
            Theme.StylePrimaryButton(btnOk);

            Button btnCancel = new Button();
            btnCancel.Text = "\u0625\u0644\u063a\u0627\u0621";
            btnCancel.Width = 90;
            btnCancel.Location = new Point(350, 430);
            btnCancel.DialogResult = DialogResult.Cancel;
            Theme.StyleSecondaryButton(btnCancel);

            Controls.Add(lblName);
            Controls.Add(_txtName);
            Controls.Add(lblItems);
            Controls.Add(_gridItems);
            Controls.Add(btnAddRow);
            Controls.Add(btnRemoveRow);
            Controls.Add(lblNotes);
            Controls.Add(_txtNotes);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            CancelButton = btnCancel;
            AcceptButton = btnOk;

            if (templateId != null)
            {
                LoadTemplate(templateId.Value);
            }
        }

        private void LoadTemplate(int templateId)
        {
            try
            {
                List<RotationTemplate> rows = RotationTemplateBLL.List();
                RotationTemplate stored = null;
                foreach (RotationTemplate candidate in rows)
                {
                    if (candidate.RotationTemplateId == templateId)
                    {
                        stored = candidate;
                        break;
                    }
                }
                if (stored == null)
                {
                    Theme.ShowError("\u0627\u0644\u0642\u0627\u0644\u0628 \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f.");
                    Close();
                    return;
                }
                _txtName.Text = stored.TemplateName;
                _txtNotes.Text = stored.Notes;
                if (stored.Items != null)
                {
                    foreach (RotationTemplateItem item in stored.Items)
                    {
                        _gridItems.Rows.Add(item.ShiftCode, item.DayCount.ToString());
                    }
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmRotationTemplateEdit.LoadTemplate");
                Theme.ShowError("\u062d\u062f\u062b \u062e\u0637\u0623 \u0623\u062b\u0646\u0627\u0621 \u062a\u062d\u0645\u064a\u0644 \u0628\u064a\u0627\u0646\u0627\u062a \u0627\u0644\u0642\u0627\u0644\u0628.");
            }
        }

        private void OnSaveClick()
        {
            try
            {
                string name = (_txtName.Text ?? string.Empty).Trim();
                string notes = (_txtNotes.Text ?? string.Empty).Trim();
                List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>();
                foreach (DataGridViewRow row in _gridItems.Rows)
                {
                    if (row.IsNewRow)
                    {
                        continue;
                    }
                    string code = row.Cells["Code"].Value == null ? "" : Convert.ToString(row.Cells["Code"].Value).Trim();
                    string daysText = row.Cells["Days"].Value == null ? "" : Convert.ToString(row.Cells["Days"].Value).Trim();
                    if (code.Length == 0 && daysText.Length == 0)
                    {
                        continue; // fully blank row: ignored
                    }
                    int days;
                    if (!int.TryParse(daysText, out days))
                    {
                        Theme.ShowError("\u0639\u062f\u062f \u0627\u0644\u0623\u064a\u0627\u0645 \u064a\u062c\u0628 \u0623\u0646 \u064a\u0643\u0648\u0646 \u0631\u0642\u0645\u064b\u0627 \u0635\u062d\u064a\u062d\u064b\u0627 \u0641\u064a \u0643\u0644 \u0635\u0641 (\u0631\u0645\u0632 \u0627\u0644\u0648\u0631\u062f\u064a\u0629 '" + code + "').");
                        return;
                    }
                    items.Add(new KeyValuePair<string, int>(code, days));
                }
                if (_templateId == null)
                {
                    RotationTemplateBLL.Create(name, notes, items);
                }
                else
                {
                    RotationTemplateBLL.Update(_templateId.Value, name, notes, items);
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
                Logger.LogError(unexpected, "FrmRotationTemplateEdit.OnSaveClick");
                Theme.ShowError("\u062d\u062f\u062b \u062e\u0637\u0623 \u0623\u062b\u0646\u0627\u0621 \u062d\u0641\u0638 \u0627\u0644\u0642\u0627\u0644\u0628.");
            }
        }
    }
}
