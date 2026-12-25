using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveEngine;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.UI.UI
{
    /// <summary>
    /// Leave-policy management screen (master-prompt sections 19.2 + 22):
    /// the live policy settings (casual maximum, ordinary rest/holiday
    /// handling, carry-over switch, fiscal-year start, balance types and the
    /// weekly rest days) in one editor, plus the policy VERSION ledger -
    /// saving writes the SettingsBLL keys through the dedicated
    /// "Leaves.Policy" path, and issuing a version snapshots the serialized
    /// policy text into LeavePolicyVersions with its effective date so every
    /// request keeps the policy it was calculated under (rule 22.1). Changing
    /// a policy here never re-applies to historical requests.
    /// Editing needs "Leaves.Policy" (re-checked inside
    /// SettingsBLL.SaveLeavePolicy and LeavePolicyStore.SaveVersion).
    /// </summary>
    public class FrmLeavePolicies : Form
    {
        private static readonly string[] RestDayNames = new string[]
        {
            "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"
        };

        private static readonly string[] RestDayArabic = new string[]
        {
            "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"
        };

        private NumericUpDown _numCasualMax;
        private CheckBox _chkHolidayExcluded;
        private CheckBox _chkRejectShiftedRest;
        private CheckBox _chkCarryOver;
        private NumericUpDown _numFiscalMonth;
        private NumericUpDown _numFiscalDay;
        private TextBox _txtBalanceTypes;
        private CheckBox[] _chkRestDays;
        private Button _btnSave;
        private Button _btnVersion;
        private Button _btnView;
        private Button _btnReload;
        private DataGridView _grid;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmLeavePolicies()
        {
            Theme.Apply(this, false);
            Text = "سياسات الإجازات";
            ClientSize = new Size(980, 600);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "سياسات الإجازات — التعديل يسري على الطلبات الجديدة فقط، وكل نسخة سياسة تُوثَّق بتاريخ سريانها";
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
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = true;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            _btnSave = new Button();
            _btnSave.Text = "حفظ السياسة";
            _btnSave.Width = 120;
            _btnSave.Click += delegate { OnSaveClick(); };
            Theme.StyleSecondaryButton(_btnSave);
            _btnVersion = new Button();
            _btnVersion.Text = "إصدار نسخة سياسة";
            _btnVersion.Width = 140;
            _btnVersion.Click += delegate { OnVersionClick(); };
            Theme.StyleSecondaryButton(_btnVersion);
            _btnView = new Button();
            _btnView.Text = "عرض نص النسخة";
            _btnView.Width = 130;
            _btnView.Click += delegate { OnViewClick(); };
            Theme.StyleSecondaryButton(_btnView);
            _btnReload = new Button();
            _btnReload.Text = "تحديث";
            _btnReload.Width = 90;
            _btnReload.Click += delegate { LoadPolicy(); LoadVersions(); };
            Theme.StyleSecondaryButton(_btnReload);

            toolbar.Controls.Add(_btnSave);
            toolbar.Controls.Add(_btnVersion);
            toolbar.Controls.Add(_btnView);
            toolbar.Controls.Add(_btnReload);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            Panel editor = BuildEditorPanel();

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            ContextMenuStrip gridMenu = new ContextMenuStrip();
            gridMenu.RightToLeft = RightToLeft.Yes;
            gridMenu.Font = Theme.Font(9.5f);
            ToolStripMenuItem miPrint = new ToolStripMenuItem("طباعة");
            miPrint.Click += delegate { GridPrintHelper.Print(_grid, "سجل نسخ السياسات"); };
            gridMenu.Items.Add(miPrint);
            _grid.ContextMenuStrip = gridMenu;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد نسخ سياسات مسجلة.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(editor);
            Controls.Add(toolbar);
            Controls.Add(header);

            bool canManage = AppContext.HasPermission("Leaves.Policy");
            _btnSave.Enabled = canManage;
            _btnVersion.Enabled = canManage;
            _btnView.Enabled = true;
            SetEditorEnabled(canManage);
            LoadPolicy();
            LoadVersions();
        }

        private void SetEditorEnabled(bool enabled)
        {
            _numCasualMax.Enabled = enabled;
            _chkHolidayExcluded.Enabled = enabled;
            _chkRejectShiftedRest.Enabled = enabled;
            _chkCarryOver.Enabled = enabled;
            _numFiscalMonth.Enabled = enabled;
            _numFiscalDay.Enabled = enabled;
            _txtBalanceTypes.Enabled = enabled;
            foreach (CheckBox check in _chkRestDays)
            {
                check.Enabled = enabled;
            }
        }

        private Panel BuildEditorPanel()
        {
            Panel editor = new Panel();
            editor.Dock = DockStyle.Top;
            editor.Height = 250;
            editor.BackColor = Theme.ToolbarColor;

            // phase 08 layout: the hand-measured right-aligned coordinates
            // (right / row / preferred-width measuring) are replaced by a
            // two-column table (caption auto-size / control stretch), same
            // pattern as FrmLeaveEdit. Same visual order as before in the
            // mirrored form: captions render on the right edge, inputs to
            // their left. All policy keys and the save/snapshot logic are
            // untouched.
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowCount = 7;
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            grid.Padding = new Padding(16, 8, 16, 6);

            Label lblCasual = MakeCaption("الحد الأقصى للإجازة العارضة في المرة الواحدة (يوم):");
            grid.Controls.Add(lblCasual, 0, 0);
            _numCasualMax = new NumericUpDown();
            _numCasualMax.DecimalPlaces = 1;
            _numCasualMax.Increment = 0.5m;
            _numCasualMax.Minimum = 0m;
            _numCasualMax.Maximum = 30m;
            _numCasualMax.Width = 80;
            grid.Controls.Add(_numCasualMax, 1, 0);

            _chkHolidayExcluded = MakeCheck("عطلة رسمية بدون وردية تُستثنى من الخصم (الاعتيادية)");
            grid.Controls.Add(_chkHolidayExcluded, 0, 1);
            grid.SetColumnSpan(_chkHolidayExcluded, 2);
            _chkRejectShiftedRest = MakeCheck("رفض الطلب كليًا إذا احتوت فترة الاعتيادية راحة/عطلة عليها وردية");
            grid.Controls.Add(_chkRejectShiftedRest, 0, 2);
            grid.SetColumnSpan(_chkRejectShiftedRest, 2);
            _chkCarryOver = MakeCheck("السماح بترحيل الأرصدة بين السنوات المالية");
            grid.Controls.Add(_chkCarryOver, 0, 3);
            grid.SetColumnSpan(_chkCarryOver, 2);

            Label lblFiscal = MakeCaption("بداية السنة المالية (شهر / يوم):");
            grid.Controls.Add(lblFiscal, 0, 4);
            FlowLayoutPanel fiscal = new FlowLayoutPanel();
            fiscal.AutoSize = true;
            fiscal.WrapContents = false;
            fiscal.Margin = new Padding(0);
            _numFiscalMonth = new NumericUpDown();
            _numFiscalMonth.Minimum = 1m;
            _numFiscalMonth.Maximum = 12m;
            _numFiscalMonth.Width = 60;
            fiscal.Controls.Add(_numFiscalMonth);
            _numFiscalDay = new NumericUpDown();
            _numFiscalDay.Minimum = 1m;
            _numFiscalDay.Maximum = 28m;
            _numFiscalDay.Width = 60;
            fiscal.Controls.Add(_numFiscalDay);
            grid.Controls.Add(fiscal, 1, 4);

            Label lblBalanceTypes = MakeCaption("أنواع الأرصدة السنوية (أكواد مفصولة بفاصلة):");
            grid.Controls.Add(lblBalanceTypes, 0, 5);
            _txtBalanceTypes = new TextBox();
            _txtBalanceTypes.Width = 200;
            grid.Controls.Add(_txtBalanceTypes, 1, 5);

            Label lblRest = MakeCaption("أيام الراحة الأسبوعية:");
            grid.Controls.Add(lblRest, 0, 6);
            FlowLayoutPanel restDays = new FlowLayoutPanel();
            restDays.AutoSize = true;
            restDays.WrapContents = false;
            restDays.Margin = new Padding(0);
            _chkRestDays = new CheckBox[7];
            for (int i = 0; i < 7; i++)
            {
                CheckBox check = new CheckBox();
                check.Text = RestDayArabic[i];
                check.AutoSize = true;
                check.Margin = new Padding(0, 3, 12, 0);
                restDays.Controls.Add(check);
                _chkRestDays[i] = check;
            }
            grid.Controls.Add(restDays, 1, 6);

            editor.Controls.Add(grid);
            return editor;
        }

        private static Label MakeCaption(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            return label;
        }

        private CheckBox MakeCheck(string text)
        {
            CheckBox check = new CheckBox();
            check.Text = text;
            check.AutoSize = true;
            return check;
        }

        private void LoadPolicy()
        {
            try
            {
                decimal casualMax;
                if (!decimal.TryParse(SettingsBLL.GetString(LeaveBLL.CasualMaxDaysKey, "2"),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out casualMax))
                {
                    casualMax = 2m;
                }
                if (casualMax < 0m)
                {
                    casualMax = 0m;
                }
                if (casualMax > 30m)
                {
                    casualMax = 30m;
                }
                _numCasualMax.Value = casualMax;
                _chkHolidayExcluded.Checked = SettingsBLL.GetBool(LeaveBLL.OrdinaryHolidayExcludedKey, true);
                _chkRejectShiftedRest.Checked = SettingsBLL.GetBool(LeaveBLL.OrdinaryRejectShiftedRestKey, true);
                _chkCarryOver.Checked = SettingsBLL.GetBool(LeaveBLL.CarryOverKey, true);

                string fiscal = SettingsBLL.GetString(LeaveBLL.FiscalYearKey, "07-01");
                int month = 7;
                int day = 1;
                if (!string.IsNullOrEmpty(fiscal) && fiscal.Length >= 5 && fiscal[2] == '-')
                {
                    int parsedMonth;
                    int parsedDay;
                    if (int.TryParse(fiscal.Substring(0, 2), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out parsedMonth))
                    {
                        month = parsedMonth;
                    }
                    if (int.TryParse(fiscal.Substring(3, 2), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out parsedDay))
                    {
                        day = parsedDay;
                    }
                }
                if (month < 1) { month = 1; }
                if (month > 12) { month = 12; }
                if (day < 1) { day = 1; }
                if (day > 28) { day = 28; }
                _numFiscalMonth.Value = month;
                _numFiscalDay.Value = day;

                _txtBalanceTypes.Text = SettingsBLL.GetString(LeaveBLL.BalanceTypesKey, "Annual,Casual");

                List<DayOfWeek> restDays = WeekRestDays.Parse(
                    SettingsBLL.GetString(WeekRestDays.SettingKey, WeekRestDays.DefaultDays));
                for (int i = 0; i < 7; i++)
                {
                    _chkRestDays[i].Checked = restDays.Contains((DayOfWeek)i);
                }
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeavePolicies.LoadPolicy");
                Theme.ShowError("حدث خطأ أثناء تحميل السياسة الحالية.");
            }
        }

        private void LoadVersions()
        {
            try
            {
                List<LeavePolicyVersionRecord> versions = LeaveBLL.PolicyVersions(200);
                _grid.Columns.Clear();
                _grid.Rows.Clear();

                AddColumn("VersionId", "#", 45);
                AddColumn("VersionCode", "رمز الإصدار", 110);
                AddColumn("EffectiveFrom", "سريان من", 90);
                AddColumn("CreatedBy", "سجّله", 110);
                AddColumn("CreatedAt", "في", 110);
                AddColumn("Notes", "ملاحظات", 220);

                foreach (LeavePolicyVersionRecord record in versions)
                {
                    int rowIndex = _grid.Rows.Add();
                    DataGridViewRow row = _grid.Rows[rowIndex];
                    row.Tag = record;
                    row.Cells["VersionId"].Value = record.VersionId;
                    row.Cells["VersionCode"].Value = record.VersionCode;
                    row.Cells["EffectiveFrom"].Value = record.EffectiveFrom == null ? "— فور الحفظ —" :
                        record.EffectiveFrom.Value.ToString("yyyy-MM-dd");
                    row.Cells["CreatedBy"].Value = UserNames.For(record.CreatedBy);
                    row.Cells["CreatedAt"].Value = record.CreatedAt == null ? null :
                        record.CreatedAt.Value.ToString("yyyy-MM-dd HH:mm");
                    row.Cells["Notes"].Value = record.Notes;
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
                Logger.LogError(unexpected, "FrmLeavePolicies.LoadVersions");
                Theme.ShowError("حدث خطأ أثناء تحميل سجل نسخ السياسات.");
            }
        }

        private void AddColumn(string name, string header, int fillWeight)
        {
            DataGridViewColumn column = new DataGridViewTextBoxColumn();
            column.Name = name;
            column.HeaderText = header;
            column.FillWeight = fillWeight;
            column.ReadOnly = true;
            _grid.Columns.Add(column);
        }

        private void OnSaveClick()
        {
            try
            {
                // Rule 22: every variable policy value goes through the
                // settings store - never a constant inside the calculators.
                SettingsBLL.SaveLeavePolicy(LeaveBLL.CasualMaxDaysKey,
                    _numCasualMax.Value.ToString(CultureInfo.InvariantCulture));
                SettingsBLL.SaveLeavePolicy(LeaveBLL.OrdinaryHolidayExcludedKey,
                    _chkHolidayExcluded.Checked ? "1" : "0");
                SettingsBLL.SaveLeavePolicy(LeaveBLL.OrdinaryRejectShiftedRestKey,
                    _chkRejectShiftedRest.Checked ? "1" : "0");
                SettingsBLL.SaveLeavePolicy(LeaveBLL.CarryOverKey,
                    _chkCarryOver.Checked ? "1" : "0");
                string fiscal = ((int)_numFiscalMonth.Value).ToString("00", CultureInfo.InvariantCulture) +
                    "-" + ((int)_numFiscalDay.Value).ToString("00", CultureInfo.InvariantCulture);
                SettingsBLL.SaveLeavePolicy(LeaveBLL.FiscalYearKey, fiscal);

                string balanceTypes = _txtBalanceTypes.Text.Trim();
                SettingsBLL.SaveLeavePolicy(LeaveBLL.BalanceTypesKey,
                    string.IsNullOrEmpty(balanceTypes) ? "Annual,Casual" : balanceTypes);

                StringBuilder restDays = new StringBuilder();
                for (int i = 0; i < 7; i++)
                {
                    if (_chkRestDays[i].Checked)
                    {
                        if (restDays.Length > 0)
                        {
                            restDays.Append(",");
                        }
                        restDays.Append(RestDayNames[i]);
                    }
                }
                SettingsBLL.SaveLeavePolicy(WeekRestDays.SettingKey,
                    restDays.Length == 0 ? WeekRestDays.DefaultDays : restDays.ToString());

                Theme.ShowInfo("تم حفظ السياسة.\nالتعديل يسري على الطلبات الجديدة فقط ولا يُعاد تطبيقه على الطلبات والحركات التاريخية (البند 22.1).");
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeavePolicies.OnSaveClick");
                Theme.ShowError("حدث خطأ أثناء حفظ السياسة.");
            }
        }

        private void OnVersionClick()
        {
            try
            {
                using (FrmPolicyVersionEdit dialog = new FrmPolicyVersionEdit())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                    // Snapshot the policy AS SAVED (rule 22.1): the version
                    // records the serialized engine policy of this moment so
                    // auditors can see exactly what a request was judged by.
                    LeavePolicy policy = new LeavePolicy();
                    policy.CasualMaxDays = _numCasualMax.Value;
                    policy.OrdinaryHolidayExcluded = _chkHolidayExcluded.Checked;
                    policy.OrdinaryRejectShiftedRest = _chkRejectShiftedRest.Checked;
                    policy.CarryForwardAllowed = _chkCarryOver.Checked;
                    LeavePolicyStore.SaveVersion(dialog.VersionCode, dialog.EffectiveFrom,
                        policy, dialog.Notes);
                    Theme.ShowInfo("تم إصدار نسخة السياسة وتوثيق نصها الكامل مع تاريخ السريان.");
                    LoadVersions();
                }
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeavePolicies.OnVersionClick");
                Theme.ShowError("حدث خطأ أثناء إصدار نسخة السياسة.");
            }
        }

        private void OnViewClick()
        {
            if (_grid.CurrentRow == null)
            {
                Theme.ShowInfo("اختر نسخة سياسة من الجدول أولاً.");
                return;
            }
            LeavePolicyVersionRecord record = _grid.CurrentRow.Tag as LeavePolicyVersionRecord;
            if (record == null)
            {
                return;
            }
            Form viewer = new Form();
            viewer.Text = "نسخة السياسة: " + record.VersionCode;
            viewer.ClientSize = new Size(560, 420);
            viewer.FormBorderStyle = FormBorderStyle.FixedDialog;
            viewer.MaximizeBox = false;
            viewer.MinimizeBox = false;
            viewer.StartPosition = FormStartPosition.CenterParent;
            Theme.Apply(viewer);
            TextBox text = new TextBox();
            text.Multiline = true;
            text.ReadOnly = true;
            text.ScrollBars = ScrollBars.Vertical;
            text.Dock = DockStyle.Fill;
            text.Font = Theme.Font(9.5f);
            text.Text = record.PolicyText;
            Button close = new Button();
            close.Text = "إغلاق";
            close.Width = 100;
            close.Dock = DockStyle.Bottom;
            close.Click += delegate { viewer.Close(); };
            Theme.StyleSecondaryButton(close);
            viewer.Controls.Add(text);
            viewer.Controls.Add(close);
            viewer.ShowDialog(this);
        }
    }
}
