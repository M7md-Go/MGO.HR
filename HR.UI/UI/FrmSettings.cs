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
    /// System settings screen (rule 11): shows every AppSettings key with its
    /// attached Arabic description and lets a user holding "Settings.Manage"
    /// edit values inline. Rows are grouped into tabs by the module prefix of
    /// the key (M2 - display-only redistribution: no key, value or rule is
    /// changed; unknown prefixes fall into a shared "other" tab). Saving goes
    /// through SettingsBLL.Save so each change is validated, cached and
    /// audited (rule 22).
    /// </summary>
    public class FrmSettings : Form
    {
        private const int MaxRows = 200;
        private const string OtherPrefix = "Other";
        private static readonly string[] KnownPrefixes = new string[] { "Fp", "Att", "Sch", "Leave", "Sec", "Alert", "Print" };
        private static readonly string[] KnownPrefixLabels = new string[]
        {
            "\u0627\u0644\u0628\u0635\u0645\u0629 \u0648\u0627\u0644\u0623\u062c\u0647\u0632\u0629",
            "\u0627\u0644\u062d\u0636\u0648\u0631 \u0648\u0627\u0644\u062a\u0623\u062e\u064a\u0631",
            "\u0627\u0644\u0648\u0631\u062f\u064a\u0627\u062a \u0648\u0627\u0644\u062c\u062f\u0627\u0648\u0644",
            "\u0627\u0644\u0625\u062c\u0627\u0632\u0627\u062a \u0648\u0627\u0644\u0623\u0631\u0635\u062f\u0629",
            "\u0627\u0644\u0623\u0645\u0627\u0646 \u0648\u0627\u0644\u062a\u0631\u062e\u064a\u0635",
            "\u0627\u0644\u062a\u0646\u0628\u064a\u0647\u0627\u062a",
            "\u0627\u0644\u0637\u0628\u0627\u0639\u0629"
        };

        private TabControl _tabs;
        private List<DataGridView> _grids;
        private Dictionary<string, string> _originalValues;
        private Button _btnSave;
        private Button _btnAdd;

        public FrmSettings()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied — RTL flow comes from the containers
            Text = "\u0627\u0644\u0625\u0639\u062f\u0627\u062f\u0627\u062a";
            ClientSize = new Size(1000, 600);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "\u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0627\u0644\u0646\u0638\u0627\u0645 \u2014 \u062c\u0645\u064a\u0639 \u0627\u0644\u0642\u0648\u0627\u0639\u062f \u0642\u0627\u0628\u0644\u0629 \u0644\u0644\u062a\u0639\u062f\u064a\u0644 \u0645\u0646 \u0647\u0646\u0627";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 52;
            toolbar.BackColor = Theme.ToolbarColor;
            // FlowLayoutPanel: RTL=Yes (inherited from the form) already reverses the flow;
            // an explicit RightToLeft cancelled that reversal and rendered the bar left-to-right.
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = false;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            _btnSave = new Button();
            _btnSave.Text = "\u062d\u0641\u0638 \u0627\u0644\u062a\u0639\u062f\u064a\u0644\u0627\u062a";
            _btnSave.Height = 30;
            Theme.StyleSuccessButton(_btnSave);
            _btnSave.Click += delegate { OnSaveClick(); };
            toolbar.Controls.Add(_btnSave);

            _btnAdd = new Button();
            _btnAdd.Text = "\u0625\u0636\u0627\u0641\u0629 \u0625\u0639\u062f\u0627\u062f";
            _btnAdd.Height = 30;
            Theme.StyleSecondaryButton(_btnAdd);
            _btnAdd.Click += delegate { OnAddClick(); };
            toolbar.Controls.Add(_btnAdd);

            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;

            Controls.Add(_tabs);
            Controls.Add(toolbar);
            Controls.Add(header);

            _btnSave.Enabled = AppContext.HasPermission("Settings.Manage");
            _btnAdd.Enabled = _btnSave.Enabled;
            Reload();
        }

        private static string PrefixOf(string key)
        {
            int dot = key.IndexOf('.');
            if (dot <= 0)
            {
                return OtherPrefix;
            }
            return key.Substring(0, dot);
        }

        private static string TabLabel(string prefix)
        {
            for (int i = 0; i < KnownPrefixes.Length; i++)
            {
                if (string.Equals(KnownPrefixes[i], prefix, StringComparison.Ordinal))
                {
                    return KnownPrefixLabels[i];
                }
            }
            return prefix == OtherPrefix ? "\u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0623\u062e\u0631\u0649" : prefix;
        }

        private void Reload()
        {
            try
            {
                _originalValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                List<AppSetting> settings = SettingsBLL.ListSettings();
                BuildTabs(settings);
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmSettings.Reload");
                Theme.ShowError("\u062d\u062f\u062b \u062e\u0637\u0623 \u0623\u062b\u0646\u0627\u0621 \u062a\u062d\u0645\u064a\u0644 \u0627\u0644\u0625\u0639\u062f\u0627\u062f\u0627\u062a.");
            }
        }

        private void BuildTabs(List<AppSetting> settings)
        {
            string selected = _tabs.SelectedTab == null ? null : _tabs.SelectedTab.Name;
            _tabs.TabPages.Clear();
            _grids = new List<DataGridView>();

            List<string> order = new List<string>();
            Dictionary<string, List<AppSetting>> groups = new Dictionary<string, List<AppSetting>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < KnownPrefixes.Length; i++)
            {
                order.Add(KnownPrefixes[i]);
                groups[KnownPrefixes[i]] = new List<AppSetting>();
            }
            order.Add(OtherPrefix);
            groups[OtherPrefix] = new List<AppSetting>();

            foreach (AppSetting setting in settings)
            {
                _originalValues[setting.SettingKey] = setting.SettingValue ?? string.Empty;
                groups[PrefixOf(setting.SettingKey)].Add(setting);
            }

            foreach (string prefix in order)
            {
                List<AppSetting> rows = groups[prefix];
                if (rows.Count == 0)
                {
                    continue;
                }
                rows.Sort(delegate(AppSetting a, AppSetting b)
                {
                    return string.Compare(a.SettingKey, b.SettingKey, StringComparison.OrdinalIgnoreCase);
                });
                DataGridView grid = CreateSettingsGrid();
                foreach (AppSetting setting in rows)
                {
                    AddSettingRow(grid, setting);
                }
                _grids.Add(grid);
                TabPage tab = new TabPage(TabLabel(prefix) + " (" + rows.Count + ")");
                tab.Name = prefix;
                tab.Controls.Add(grid);
                _tabs.TabPages.Add(tab);
            }

            if (_grids.Count == 0)
            {
                DataGridView grid = CreateSettingsGrid();
                _grids.Add(grid);
                TabPage tab = new TabPage("\u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0623\u062e\u0631\u0649");
                tab.Name = OtherPrefix;
                tab.Controls.Add(grid);
                _tabs.TabPages.Add(tab);
            }

            if (selected != null)
            {
                foreach (TabPage page in _tabs.TabPages)
                {
                    if (string.Equals(page.Name, selected, StringComparison.Ordinal))
                    {
                        _tabs.SelectedTab = page;
                        break;
                    }
                }
            }
        }

        private DataGridView CreateSettingsGrid()
        {
            DataGridView grid = new DataGridView();
            Theme.StyleGrid(grid);
            grid.ReadOnly = false;
            grid.Dock = DockStyle.Fill;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            DataGridViewTextBoxColumn colKey = new DataGridViewTextBoxColumn();
            colKey.Name = "SettingKey";
            colKey.HeaderText = "\u0627\u0644\u0645\u0641\u062a\u0627\u062d";
            colKey.ReadOnly = true;
            colKey.FillWeight = 30;

            DataGridViewTextBoxColumn colDesc = new DataGridViewTextBoxColumn();
            colDesc.Name = "SettingDesc";
            colDesc.HeaderText = "\u0627\u0644\u0648\u0635\u0641";
            colDesc.ReadOnly = true;
            colDesc.FillWeight = 42;

            DataGridViewTextBoxColumn colValue = new DataGridViewTextBoxColumn();
            colValue.Name = "SettingValue";
            colValue.HeaderText = "\u0627\u0644\u0642\u064a\u0645\u0629";
            colValue.FillWeight = 18;

            DataGridViewTextBoxColumn colUpdated = new DataGridViewTextBoxColumn();
            colUpdated.Name = "UpdatedAt";
            colUpdated.HeaderText = "\u0622\u062e\u0631 \u062a\u062d\u062f\u064a\u062b";
            colUpdated.ReadOnly = true;
            colUpdated.FillWeight = 10;

            grid.Columns.Add(colKey);
            grid.Columns.Add(colDesc);
            grid.Columns.Add(colValue);
            grid.Columns.Add(colUpdated);
            return grid;
        }

        private void AddSettingRow(DataGridView grid, AppSetting setting)
        {
            int rowIndex = grid.Rows.Add();
            DataGridViewRow row = grid.Rows[rowIndex];
            row.Cells["SettingKey"].Value = setting.SettingKey;
            row.Cells["SettingDesc"].Value = setting.SettingDesc;
            row.Cells["SettingValue"].Value = setting.SettingValue;
            row.Cells["UpdatedAt"].Value = setting.UpdatedAt == null ? "-" :
                setting.UpdatedAt.Value.ToString("yyyy-MM-dd HH:mm");
        }

        private void OnAddClick()
        {
            try
            {
                using (FrmSettingEdit dialog = new FrmSettingEdit())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                    SettingsBLL.Create(dialog.SettingKey, dialog.SettingValue, dialog.SettingDesc);
                }
                Theme.ShowInfo("\u062a\u0645\u062a \u0625\u0636\u0627\u0641\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f \u0627\u0644\u062c\u062f\u064a\u062f \u0648\u062a\u0633\u062c\u064a\u0644 \u0627\u0644\u0639\u0645\u0644\u064a\u0629.");
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmSettings.OnAddClick");
                Theme.ShowError("\u062d\u062f\u062b \u062e\u0637\u0623 \u0623\u062b\u0646\u0627\u0621 \u0625\u0636\u0627\u0641\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f.");
            }
        }

        private void OnSaveClick()
        {
            try
            {
                int savedCount = 0;
                int scanned = 0;
                foreach (DataGridView grid in _grids)
                {
                    for (int i = 0; i < grid.Rows.Count && scanned < MaxRows; i++)
                    {
                        scanned++;
                        DataGridViewRow row = grid.Rows[i];
                        string key = row.Cells["SettingKey"].Value as string;
                        if (string.IsNullOrEmpty(key))
                        {
                            continue;
                        }
                        string newValue = row.Cells["SettingValue"].Value as string ?? string.Empty;
                        if (newValue.Trim().Length == 0)
                        {
                            throw new BusinessException("\u0642\u064a\u0645\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f '" + key + "' \u0645\u0637\u0644\u0648\u0628\u0629 \u0648\u0644\u0627 \u064a\u0645\u0643\u0646 \u062a\u0631\u0643\u0647\u0627 \u0641\u0627\u0631\u063a\u0629.");
                        }
                        if (newValue.Length > 200)
                        {
                            throw new BusinessException("\u0642\u064a\u0645\u0629 \u0627\u0644\u0625\u0639\u062f\u0627\u062f '" + key + "' \u062a\u062a\u062c\u0627\u0648\u0632 200 \u062d\u0631\u0641.");
                        }
                        string oldValue;
                        if (!_originalValues.TryGetValue(key, out oldValue) ||
                            string.Equals(oldValue, newValue, StringComparison.Ordinal))
                        {
                            continue;
                        }
                        SettingsBLL.Save(key, newValue);
                        _originalValues[key] = newValue;
                        savedCount++;
                    }
                }
                if (savedCount == 0)
                {
                    Theme.ShowInfo("\u0644\u0627 \u062a\u0648\u062c\u062f \u062a\u0639\u062f\u064a\u0644\u0627\u062a \u0644\u0644\u062d\u0641\u0638.");
                    return;
                }
                SettingsBLL.Refresh();
                Theme.ShowInfo("\u062a\u0645 \u062d\u0641\u0638 " + savedCount + " \u0625\u0639\u062f\u0627\u062f\u064b\u0627 \u0628\u0646\u062c\u0627\u062d \u0648\u062a\u0633\u062c\u064a\u0644 \u0627\u0644\u0639\u0645\u0644\u064a\u0629.");
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmSettings.OnSaveClick");
                Theme.ShowError("\u062d\u062f\u062b \u062e\u0637\u0623 \u0623\u062b\u0646\u0627\u0621 \u062d\u0641\u0638 \u0627\u0644\u0625\u0639\u062f\u0627\u062f\u0627\u062a.");
            }
        }
    }
}
