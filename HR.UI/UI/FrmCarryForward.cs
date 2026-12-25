using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveManagement;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.UI.UI
{
    /// <summary>
    /// Carry-forward management screen (master-prompt sections 19.2 + 5.5):
    /// the global carry-over switch, the per-balance-type day caps
    /// (-1 = uncapped, 0 = nothing carried), a DRY-RUN preview of what would
    /// move from targetYear-1 into targetYear, and the audited run itself.
    /// Every movement is written by CarryForwardBLL/LeaveDAL.ApplyCarryForward
    /// as ONE atomic out/in ledger pair with an idempotency guard - a repeated
    /// run can never deduct or credit twice (rules 10/23). The preview is
    /// read-only; the run and the settings editor need "Leaves.Adjust"
    /// (re-checked inside the BLL).
    /// </summary>
    public class FrmCarryForward : Form
    {
        private CheckBox _chkCarryOver;
        private List<NumericUpDown> _typeCaps;
        private List<string> _typeCodes;
        private NumericUpDown _numYear;
        private DataGridView _grid;
        private Button _btnPreview;
        private Button _btnRun;
        private Button _btnSaveCaps;
        private bool _suppressCarryOverEvent;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmCarryForward()
        {
            Theme.Apply(this, false);
            Text = "إدارة الترحيل";
            ClientSize = new Size(920, 620);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "ترحيل الأرصدة — معاينة ثم تنفيذ موثق: كل حركة زوج قيدين (خروج/دخول) ذريّة ولا تتكرر أبدًا";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            Panel settings = BuildSettingsPanel();

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 88;
            toolbar.BackColor = Theme.ToolbarColor;
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = true;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            Label lblYear = new Label();
            lblYear.Text = "سنة الترحيل:";
            lblYear.AutoSize = true;
            lblYear.Margin = new Padding(3, 10, 3, 0);

            _numYear = new NumericUpDown();
            _numYear.Minimum = 1900m;
            _numYear.Maximum = 2200m;
            _numYear.Value = LeaveBLL.BalanceYearFor(DateTime.Now);
            _numYear.Width = 80;
            _numYear.Margin = new Padding(3, 8, 3, 0);

            _btnPreview = new Button();
            _btnPreview.Text = "معاينة";
            _btnPreview.Width = 100;
            _btnPreview.Margin = new Padding(3, 8, 3, 0);
            Theme.StyleSecondaryButton(_btnPreview);
            _btnPreview.Click += delegate { LoadPreview(); };

            _btnRun = new Button();
            _btnRun.Text = "تنفيذ الترحيل";
            _btnRun.Width = 130;
            _btnRun.Margin = new Padding(3, 8, 3, 0);
            Theme.StylePrimaryButton(_btnRun);
            _btnRun.Click += delegate { OnRunClick(); };

            toolbar.Controls.Add(lblYear);
            toolbar.Controls.Add(_numYear);
            toolbar.Controls.Add(_btnPreview);
            toolbar.Controls.Add(_btnRun);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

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
            miPrint.Click += delegate { GridPrintHelper.Print(_grid, "معاينة ترحيل الأرصدة"); };
            gridMenu.Items.Add(miPrint);
            _grid.ContextMenuStrip = gridMenu;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد أرصدة قابلة للترحيل لهذا العام المالي.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(settings);
            Controls.Add(header);

            bool canAdjust = AppContext.HasPermission("Leaves.Adjust");
            _chkCarryOver.Enabled = canAdjust;
            _btnSaveCaps.Enabled = canAdjust;
            _btnRun.Enabled = canAdjust;
            SetCapsEnabled(canAdjust);
            LoadCaps();
            LoadPreview();
        }

        private Panel BuildSettingsPanel()
        {
            Panel settings = new Panel();
            settings.Dock = DockStyle.Top;
            settings.Height = 96;
            settings.BackColor = Theme.ToolbarColor;

            _chkCarryOver = new CheckBox();
            _chkCarryOver.Text = "السماح بترحيل الأرصدة بين السنوات المالية (Leave.AllowCarryOver)";
            _chkCarryOver.AutoSize = true;
            _chkCarryOver.Location = new Point(600, 12);
            _chkCarryOver.CheckedChanged += delegate { OnCarryOverChanged(); };

            Label lblCaps = new Label();
            lblCaps.Text = "الحد الأقصى لأيام الترحيل لكل نوع (−1 بلا حد، 0 لا ترحيل):";
            lblCaps.AutoSize = true;
            lblCaps.Location = new Point(600, 40);

            _typeCaps = new List<NumericUpDown>();
            _typeCodes = new List<string>();
            List<string> codes = LeaveBLL.BalanceTypeCodes();
            int x = 480;
            foreach (string code in codes)
            {
                Label label = new Label();
                label.Text = code;
                label.AutoSize = true;
                label.Location = new Point(x + 60, 42);
                NumericUpDown num = new NumericUpDown();
                num.Minimum = -1m;
                num.Maximum = 3650m;
                num.Location = new Point(x, 39);
                num.Width = 58;
                settings.Controls.Add(label);
                settings.Controls.Add(num);
                _typeCaps.Add(num);
                _typeCodes.Add(code);
                x -= 130;
            }

            _btnSaveCaps = new Button();
            _btnSaveCaps.Text = "حفظ الحدود";
            _btnSaveCaps.Width = 110;
            _btnSaveCaps.Location = new Point(30, 36);
            Theme.StyleSecondaryButton(_btnSaveCaps);
            _btnSaveCaps.Click += delegate { OnSaveCapsClick(); };

            settings.Controls.Add(_chkCarryOver);
            settings.Controls.Add(lblCaps);
            settings.Controls.Add(_btnSaveCaps);
            return settings;
        }

        private void SetCapsEnabled(bool enabled)
        {
            foreach (NumericUpDown cap in _typeCaps)
            {
                cap.Enabled = enabled;
            }
        }

        private void LoadCaps()
        {
            try
            {
                _suppressCarryOverEvent = true; // load, don't re-save what we read
                try
                {
                    _chkCarryOver.Checked = SettingsBLL.GetBool(LeaveBLL.CarryOverKey, true);
                }
                finally
                {
                    _suppressCarryOverEvent = false;
                }
                for (int i = 0; i < _typeCodes.Count; i++)
                {
                    _typeCaps[i].Value = CarryForwardBLL.MaxDaysFor(_typeCodes[i]);
                }            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmCarryForward.LoadCaps");
                Theme.ShowError("حدث خطأ أثناء تحميل إعدادات الترحيل.");
            }
        }

        private void OnCarryOverChanged()
        {
            if (_suppressCarryOverEvent)
            {
                return; // programmatic update, not a user decision
            }
            try
            {
                SettingsBLL.SaveLeaveBalance(LeaveBLL.CarryOverKey,
                    _chkCarryOver.Checked ? "1" : "0");
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
                // restore the visual state to the stored value without recursing
                _suppressCarryOverEvent = true;
                try
                {
                    _chkCarryOver.Checked = SettingsBLL.GetBool(LeaveBLL.CarryOverKey, true);
                }
                finally
                {
                    _suppressCarryOverEvent = false;
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmCarryForward.OnCarryOverChanged");
                Theme.ShowError("حدث خطأ أثناء حفظ مفتاح الترحيل.");
            }
        }

        private void OnSaveCapsClick()
        {
            try
            {
                for (int i = 0; i < _typeCodes.Count; i++)
                {
                    CarryForwardBLL.SaveMaxDays(_typeCodes[i], _typeCaps[i].Value);
                }
                Theme.ShowInfo("تم حفظ حدود الترحيل لكل نوع.");
                LoadPreview();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmCarryForward.OnSaveCapsClick");
                Theme.ShowError("حدث خطأ أثناء حفظ حدود الترحيل.");
            }
        }

        private void LoadPreview()
        {
            try
            {
                int year = (int)_numYear.Value;
                List<CarryForwardRow> rows = CarryForwardBLL.Preview(year);
                _grid.Columns.Clear();
                _grid.Rows.Clear();

                AddColumn("EmployeeName", "الموظف", 150);
                AddColumn("TypeName", "نوع الإجازة", 100);
                AddColumn("RemainingDays", "المتبقي", 80);
                AddColumn("CarriedDays", "سيُرحّل", 80);
                AddColumn("ExpiredDays", "سيسقط", 80);
                AddColumn("Note", "ملاحظة", 240);

                foreach (CarryForwardRow view in rows)
                {
                    int rowIndex = _grid.Rows.Add();
                    DataGridViewRow row = _grid.Rows[rowIndex];
                    row.Tag = view;
                    row.Cells["EmployeeName"].Value = view.EmployeeName;
                    row.Cells["TypeName"].Value = view.TypeName;
                    row.Cells["RemainingDays"].Value = view.RemainingDays.ToString("0.##", CultureInfo.InvariantCulture);
                    row.Cells["CarriedDays"].Value = view.CarriedDays.ToString("0.##", CultureInfo.InvariantCulture);
                    row.Cells["ExpiredDays"].Value = view.ExpiredDays.ToString("0.##", CultureInfo.InvariantCulture);
                    row.Cells["Note"].Value = view.Note;
                    if (view.AlreadyCarried)
                    {
                        row.DefaultCellStyle.BackColor = Theme.StatusOk;
                    }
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
                Logger.LogError(unexpected, "FrmCarryForward.LoadPreview");
                Theme.ShowError("حدث خطأ أثناء بناء معاينة الترحيل.");
            }
        }

        private void OnRunClick()
        {
            try
            {
                int year = (int)_numYear.Value;
                if (!Theme.Confirm("تنفيذ الترحيل إلى السنة " + year + "؟\n" +
                    "لكل موظف/نوع ستنشأ حركتان موثقتان (خروج من السنة السابقة ودخول للسنة الجديدة)، " +
                    "والعملية آمنة ضد التكرار — لن يُرحَّل رصيد سبق ترحيله."))
                {
                    return;
                }
                int executed = CarryForwardBLL.Run(year);
                Theme.ShowInfo("تم تنفيذ الترحيل: " + executed + " حركة.\n" +
                    "الحركات المسجلة ظاهرة في دفتر حركات الأرصدة (FrmLeaveLedger).");
                LoadPreview();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmCarryForward.OnRunClick");
                Theme.ShowError("حدث خطأ أثناء تنفيذ الترحيل.");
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
    }
}
