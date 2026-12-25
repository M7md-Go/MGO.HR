using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.UI.UI
{
    /// <summary>
    /// Fiscal-years screen (master-prompt section 19.2 / 5.1): shows the
    /// fiscal windows derived from the "Leave.FiscalYearStart" setting
    /// (1 July by default, adjustable on the policies screen) for the years
    /// around today, marks the current one, and shows how many balance rows
    /// are already initialized per year - so the manager can see which
    /// fiscal year still needs its opening balances (rule 5.2: balances are
    /// entered per year; past years stay untouched as independent records -
    /// rule 5.3). The window list is COMPUTED from the setting, so a fiscal
    /// year can never be entered twice.
    /// "إدخال أرصدة السنة" needs "Leaves.Balances" (the batch entry screen
    /// and its BLL re-check the permission again).
    /// </summary>
    public class FrmFiscalYears : Form
    {
        private DataGridView _grid;
        private Button _btnBalances;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmFiscalYears()
        {
            Theme.Apply(this, false);
            Text = "السنوات المالية";
            ClientSize = new Size(860, 480);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "السنوات المالية — النوافذ محسوبة من إعداد بداية السنة (السياسات)، وكل سنة أرصدتها سجل مستقل لا يُعدَّل تاريخيًا";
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

            Button btnReload = new Button();
            btnReload.Text = "تحديث";
            btnReload.Width = 90;
            Theme.StyleSecondaryButton(btnReload);
            btnReload.Click += delegate { LoadYears(); };

            _btnBalances = new Button();
            _btnBalances.Text = "إدخال أرصدة السنة";
            _btnBalances.Width = 160;
            Theme.StyleSecondaryButton(_btnBalances);
            _btnBalances.Click += delegate { OnBalancesClick(); };

            toolbar.Controls.Add(btnReload);
            toolbar.Controls.Add(_btnBalances);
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
            miPrint.Click += delegate { GridPrintHelper.Print(_grid, "السنوات المالية"); };
            gridMenu.Items.Add(miPrint);
            _grid.ContextMenuStrip = gridMenu;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد سنوات مالية.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            _btnBalances.Enabled = AppContext.HasPermission("Leaves.Balances");
            LoadYears();
        }

        private void LoadYears()
        {
            try
            {
                int currentYear = LeaveBLL.BalanceYearFor(DateTime.Now);
                List<int[]> rows = new List<int[]>(); // year + balance count pairs loaded below
                _grid.Columns.Clear();
                _grid.Rows.Clear();

                AddColumn("Year", "السنة", 100);
                AddColumn("From", "البداية", 100);
                AddColumn("To", "النهاية", 100);
                AddColumn("State", "الحالة", 110);
                AddColumn("Balances", "سجلات الأرصدة", 110);

                for (int year = currentYear - 5; year <= currentYear + 2; year++)
                {
                    DateTime start = LeaveBLL.FiscalStart(year);
                    DateTime end = LeaveBLL.FiscalEnd(year);
                    int balanceCount = LeaveBLL.CountBalances(year);

                    int rowIndex = _grid.Rows.Add();
                    DataGridViewRow row = _grid.Rows[rowIndex];
                    row.Cells["Year"].Value = year + " / " + (year + 1);
                    row.Cells["From"].Value = start.ToString("yyyy-MM-dd");
                    row.Cells["To"].Value = end.ToString("yyyy-MM-dd");
                    if (year == currentYear)
                    {
                        row.Cells["State"].Value = "السنة الحالية";
                        row.DefaultCellStyle.BackColor = Theme.StatusOk;
                    }
                    else if (year < currentYear)
                    {
                        row.Cells["State"].Value = "منتهية";
                    }
                    else
                    {
                        row.Cells["State"].Value = "قادمة";
                    }
                    row.Cells["Balances"].Value = balanceCount.ToString();
                    row.Tag = year;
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
                Logger.LogError(unexpected, "FrmFiscalYears.LoadYears");
                Theme.ShowError("حدث خطأ أثناء تحميل السنوات المالية.");
            }
        }

        private void OnBalancesClick()
        {
            try
            {
                using (FrmBalanceEntry dialog = new FrmBalanceEntry())
                {
                    dialog.ShowDialog(this);
                }
                LoadYears();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmFiscalYears.OnBalancesClick");
                Theme.ShowError("حدث خطأ أثناء فتح شاشة إدخال الأرصدة.");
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
