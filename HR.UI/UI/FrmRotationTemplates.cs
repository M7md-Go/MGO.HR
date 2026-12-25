using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.UI.UI
{
    /// <summary>
    /// Fixed work-rotation templates (ENT2): organization-configured named
    /// templates, each an ordered list of (shift code, day count) slots, used
    /// by the monthly schedule rotation fill. Writes are gated by
    /// "Schedule.RotationManage" inside RotationTemplateBLL.
    /// </summary>
    public class FrmRotationTemplates : Form
    {
        private Button _btnRefresh;
        private Button _btnAdd;
        private Button _btnEdit;
        private Button _btnDelete;
        private DataGridView _grid;
        private List<RotationTemplate> _rows;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmRotationTemplates()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied - RTL flow comes from the containers
            Text = "\u0642\u0648\u0627\u0644\u0628 \u0623\u0646\u0638\u0645\u0629 \u0627\u0644\u0639\u0645\u0644 \u0627\u0644\u062b\u0627\u0628\u062a\u0629";
            ClientSize = new Size(940, 540);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "\u0642\u0648\u0627\u0644\u0628 \u0623\u0646\u0638\u0645\u0629 \u0627\u0644\u0639\u0645\u0644 \u0627\u0644\u062b\u0627\u0628\u062a\u0629 \u2014 \u062a\u0646\u0627\u0648\u0628 \u0627\u0644\u0648\u0631\u062f\u064a\u0627\u062a \u0628\u0639\u062f\u062f \u0623\u064a\u0627\u0645 \u0643\u0644 \u0648\u0631\u062f\u064a\u0629";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 46;
            toolbar.BackColor = Theme.ToolbarColor;
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = false;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            _btnRefresh = new Button();
            _btnRefresh.Text = "\u062a\u062d\u062f\u064a\u062b";
            _btnRefresh.Height = 30;
            _btnRefresh.Click += delegate { Reload(); };
            Theme.StyleSecondaryButton(_btnRefresh);

            _btnAdd = new Button();
            _btnAdd.Text = "\u0642\u0627\u0644\u0628 \u062c\u062f\u064a\u062f";
            _btnAdd.Height = 30;
            _btnAdd.Click += delegate { OnAddClick(); };
            Theme.StyleSecondaryButton(_btnAdd);

            _btnEdit = new Button();
            _btnEdit.Text = "\u062a\u0639\u062f\u064a\u0644";
            _btnEdit.Height = 30;
            _btnEdit.Click += delegate { OnEditClick(); };
            Theme.StyleSecondaryButton(_btnEdit);

            _btnDelete = new Button();
            _btnDelete.Text = "\u062d\u0630\u0641";
            _btnDelete.Height = 30;
            _btnDelete.Click += delegate { OnDeleteClick(); };
            Theme.StyleDangerButton(_btnDelete);

            toolbar.Controls.Add(_btnRefresh);
            toolbar.Controls.Add(_btnAdd);
            toolbar.Controls.Add(_btnEdit);
            toolbar.Controls.Add(_btnDelete);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.CellDoubleClick += delegate { OnEditClick(); };

            ContextMenuStrip gridMenu = new ContextMenuStrip();
            gridMenu.RightToLeft = RightToLeft.Yes;
            gridMenu.Font = Theme.Font(9.5f);
            ToolStripMenuItem miAdd = new ToolStripMenuItem("\u0642\u0627\u0644\u0628 \u062c\u062f\u064a\u062f");
            miAdd.Click += delegate { OnAddClick(); };
            ToolStripMenuItem miEdit = new ToolStripMenuItem("\u062a\u0639\u062f\u064a\u0644");
            miEdit.Click += delegate { OnEditClick(); };
            ToolStripMenuItem miDelete = new ToolStripMenuItem("\u062d\u0630\u0641");
            miDelete.Click += delegate { OnDeleteClick(); };
            gridMenu.Items.Add(miAdd);
            gridMenu.Items.Add(miEdit);
            gridMenu.Items.Add(miDelete);
            _grid.ContextMenuStrip = gridMenu;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد قوالب تدوير معرّفة.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            bool canManage = AppContext.HasPermission(RotationTemplateBLL.ManagePermission);
            _btnAdd.Enabled = canManage;
            _btnEdit.Enabled = canManage;
            _btnDelete.Enabled = canManage;
            Reload();
        }

        private RotationTemplate SelectedTemplate()
        {
            if (_grid.CurrentRow == null)
            {
                return null;
            }
            return _grid.CurrentRow.Tag as RotationTemplate;
        }

        private void Reload()
        {
            try
            {
                _rows = RotationTemplateBLL.List();
                _grid.Columns.Clear();
                _grid.Rows.Clear();

                AddColumn("Name", "\u0627\u0633\u0645 \u0627\u0644\u0642\u0627\u0644\u0628", 180);
                AddColumn("Pattern", "\u0627\u0644\u062a\u0646\u0627\u0648\u0628 (\u0631\u0645\u0632 \u00d7 \u0639\u062f\u062f \u0627\u0644\u0623\u064a\u0627\u0645)", 380);
                AddColumn("Notes", "\u0645\u0644\u0627\u062d\u0638\u0627\u062a", 240);

                foreach (RotationTemplate template in _rows)
                {
                    int rowIndex = _grid.Rows.Add();
                    DataGridViewRow row = _grid.Rows[rowIndex];
                    row.Tag = template;
                    row.Cells["Name"].Value = template.TemplateName;
                    row.Cells["Pattern"].Value = Describe(template);
                    row.Cells["Notes"].Value = template.Notes;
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
                Logger.LogError(unexpected, "FrmRotationTemplates.Reload");
                Theme.ShowError("\u062d\u062f\u062b \u062e\u0637\u0623 \u0623\u062b\u0646\u0627\u0621 \u062a\u062d\u0645\u064a\u0644 \u0627\u0644\u0642\u0648\u0627\u0644\u0628.");
            }
        }

        private static string Describe(RotationTemplate template)
        {
            if (template.Items == null || template.Items.Count == 0)
            {
                return "\u2014";
            }
            List<string> parts = new List<string>();
            foreach (RotationTemplateItem item in template.Items)
            {
                parts.Add(item.ShiftCode + " \u00d7 " + item.DayCount + " \u064a\u0648\u0645");
            }
            return string.Join(" \u2192 ", parts.ToArray());
        }

        private void OnAddClick()
        {
            FrmRotationTemplateEdit dialog = new FrmRotationTemplateEdit(null);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                Reload();
            }
        }

        private void OnEditClick()
        {
            RotationTemplate template = SelectedTemplate();
            if (template == null)
            {
                Theme.ShowInfo("\u0627\u062e\u062a\u0631 \u0642\u0627\u0644\u0628\u064b\u0627 \u0645\u0646 \u0627\u0644\u0642\u0627\u0626\u0645\u0629 \u0623\u0648\u0644\u0627\u064b.");
                return;
            }
            FrmRotationTemplateEdit dialog = new FrmRotationTemplateEdit(template.RotationTemplateId);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                Reload();
            }
        }

        private void OnDeleteClick()
        {
            RotationTemplate template = SelectedTemplate();
            if (template == null)
            {
                Theme.ShowInfo("\u0627\u062e\u062a\u0631 \u0642\u0627\u0644\u0628\u064b\u0627 \u0645\u0646 \u0627\u0644\u0642\u0627\u0626\u0645\u0629 \u0623\u0648\u0644\u0627\u064b.");
                return;
            }
            if (!Theme.Confirm("\u062d\u0630\u0641 \u0627\u0644\u0642\u0627\u0644\u0628 '" + template.TemplateName + "'\u061f \u0627\u0644\u062c\u062f\u0648\u0644 \u0627\u0644\u0634\u0647\u0631\u064a \u0627\u0644\u0645\u062d\u0641\u0648\u0638 \u0644\u0627 \u064a\u062a\u0623\u062b\u0631 \u2014 \u0627\u0644\u0642\u0627\u0644\u0628 \u064a\u064f\u0633\u062a\u062e\u062f\u0645 \u0641\u0642\u0637 \u0639\u0646\u062f \u0627\u0644\u062a\u0637\u0628\u064a\u0642 \u0627\u0644\u062c\u062f\u064a\u062f."))
            {
                return;
            }
            try
            {
                RotationTemplateBLL.Delete(template.RotationTemplateId);
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmRotationTemplates.OnDeleteClick");
                Theme.ShowError("\u062d\u062f\u062b \u062e\u0637\u0623 \u0623\u062b\u0646\u0627\u0621 \u062d\u0630\u0641 \u0627\u0644\u0642\u0627\u0644\u0628.");
            }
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
