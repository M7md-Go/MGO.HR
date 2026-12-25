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
    /// General month-lock screen: lists the currently locked months, locks a
    /// year/month (nothing can then be added or modified in that month) and
    /// unlocks with a mandatory reason. Lock/unlock are permission-gated and
    /// audited in MonthLockBLL; this form only collects input and shows state.
    /// </summary>
    public class FrmMonthLocks : Form
    {
        private NumericUpDown _numYear;
        private ComboBox _cboMonth;
        private TextBox _txtReason;
        private DataGridView _grid;
        private Button _btnLock;
        private Button _btnUnlock;
        private bool _canUnlock;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmMonthLocks()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied - RTL flow comes from the containers
            Text = "أقفال الأشهر";
            ClientSize = new Size(860, 540);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            _canUnlock = AppContext.HasAnyPermission(new string[] { "System.MonthLock", "Schedule.Unlock" });

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "أقفال الأشهر — الشهر المقفل لا يمكن الإضافة أو التعديل عليه في أي بيانات";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 104;
            toolbar.BackColor = Theme.ToolbarColor;
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = false;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            Label lblYear = new Label();
            lblYear.Text = "السنة:";
            lblYear.AutoSize = true;
            lblYear.Margin = new Padding(3, 10, 3, 0);

            _numYear = new NumericUpDown();
            _numYear.Minimum = 2000;
            _numYear.Maximum = 2100;
            _numYear.Value = DateTime.Now.Year;
            _numYear.Width = 80;
            _numYear.Margin = new Padding(3, 8, 3, 0);

            Label lblMonth = new Label();
            lblMonth.Text = "الشهر:";
            lblMonth.AutoSize = true;
            lblMonth.Margin = new Padding(10, 10, 3, 0);

            _cboMonth = new ComboBox();
            _cboMonth.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboMonth.Width = 120;
            _cboMonth.Margin = new Padding(3, 8, 3, 0);
            for (int month = 1; month <= 12; month++)
            {
                _cboMonth.Items.Add(month.ToString("00") + " / " + ArMonthName(month));
            }
            _cboMonth.SelectedIndex = DateTime.Now.Month - 1;

            _btnLock = new Button();
            _btnLock.Text = "قفل الشهر";
            _btnLock.Height = 30;
            _btnLock.Enabled = AppContext.HasAnyPermission(new string[] { "System.MonthLock", "Schedule.Approve" });
            _btnLock.Click += delegate { Theme.RunBusy(_btnLock, OnLockClick); };
            Theme.StylePrimaryButton(_btnLock);

            Label lblReason = new Label();
            lblReason.Text = "سبب الفتح (إلزامي):";
            lblReason.AutoSize = true;
            lblReason.Margin = new Padding(14, 10, 3, 0);

            _txtReason = new TextBox();
            _txtReason.Width = 320;
            _txtReason.Margin = new Padding(3, 8, 3, 0);

            _btnUnlock = new Button();
            _btnUnlock.Text = "فتح الشهر";
            _btnUnlock.Height = 30;
            _btnUnlock.Enabled = _canUnlock;
            _btnUnlock.Click += delegate { Theme.RunBusy(_btnUnlock, OnUnlockClick); };
            Theme.StyleSecondaryButton(_btnUnlock);

            Button btnRefresh = new Button();
            btnRefresh.Text = "تحديث";
            btnRefresh.Height = 30;
            btnRefresh.Click += delegate { Reload(); };
            Theme.StyleSecondaryButton(btnRefresh);

            toolbar.Controls.Add(lblYear);
            toolbar.Controls.Add(_numYear);
            toolbar.Controls.Add(lblMonth);
            toolbar.Controls.Add(_cboMonth);
            toolbar.Controls.Add(_btnLock);
            toolbar.Controls.Add(lblReason);
            toolbar.Controls.Add(_txtReason);
            toolbar.Controls.Add(_btnUnlock);
            toolbar.Controls.Add(btnRefresh);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد أقفال للأشهر في هذا الملف — كل الأشهر مفتوحة.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            Reload();
        }

        private void OnLockClick()
        {
            try
            {
                int year = (int)_numYear.Value;
                int month = _cboMonth.SelectedIndex + 1;
                if (!Theme.Confirm("قفل الشهر " + MonthLockBLL.MonthKey(year, month) +
                    "؟ لن يمكن الإضافة أو التعديل على أي بيانات فيه حتى فتحه."))
                {
                    return;
                }
                MonthLockBLL.LockMonth(year, month);
                Theme.ShowInfo("تم قفل الشهر " + MonthLockBLL.MonthKey(year, month) + ".");
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthLocks.OnLockClick");
                Theme.ShowError("حدث خطأ أثناء قفل الشهر.");
            }
        }

        private void OnUnlockClick()
        {
            try
            {
                if (_grid.CurrentRow == null || _grid.CurrentRow.Tag == null)
                {
                    Theme.ShowError("اختر شهراً مقفلاً من الجدول أولاً.");
                    return;
                }
                MonthlyShiftLock selected = (MonthlyShiftLock)_grid.CurrentRow.Tag;
                string reason = _txtReason.Text == null ? string.Empty : _txtReason.Text.Trim();
                MonthLockBLL.UnlockMonth(selected.YearVal ?? 0, selected.MonthVal ?? 0, reason);
                Theme.ShowInfo("تم فتح الشهر " + MonthLockBLL.MonthKey(selected.YearVal ?? 0, selected.MonthVal ?? 0) +
                    " — السبب مُسجَّل في سجل العمليات.");
                _txtReason.Text = string.Empty;
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthLocks.OnUnlockClick");
                Theme.ShowError("حدث خطأ أثناء فتح الشهر.");
            }
        }

        private void Reload()
        {
            try
            {
                List<MonthlyShiftLock> rows = MonthLockBLL.LockedMonths();
                _grid.Columns.Clear();
                _grid.Rows.Clear();

                AddColumn("Month", "الشهر", 20);
                AddColumn("LockedAt", "وقت القفل", 25);
                AddColumn("LockedBy", "بواسطة", 25);
                AddColumn("UnlockedAt", "وقت الفتح", 15);
                AddColumn("UnlockReason", "سبب الفتح", 15);

                foreach (MonthlyShiftLock lockRow in rows)
                {
                    int rowIndex = _grid.Rows.Add();
                    DataGridViewRow row = _grid.Rows[rowIndex];
                    row.Tag = lockRow;
                    int year = lockRow.YearVal ?? 0;
                    int month = lockRow.MonthVal ?? 0;
                    row.Cells["Month"].Value = lockRow.IsLocked == true
                        ? MonthLockBLL.MonthKey(year, month)
                        : MonthLockBLL.MonthKey(year, month) + " (مفتوح)";
                    row.Cells["LockedAt"].Value = lockRow.LockedAt == null ? "-" :
                        lockRow.LockedAt.Value.ToString("yyyy-MM-dd HH:mm");
                    row.Cells["LockedBy"].Value = UserNames.For(lockRow.LockedBy);
                    row.Cells["UnlockedAt"].Value = lockRow.UnlockedAt == null ? "-" :
                        lockRow.UnlockedAt.Value.ToString("yyyy-MM-dd HH:mm");
                    row.Cells["UnlockReason"].Value = string.IsNullOrEmpty(lockRow.UnlockReason) ? "-" : lockRow.UnlockReason;
                    if (lockRow.IsLocked != true)
                    {
                        row.DefaultCellStyle.ForeColor = Theme.StatusOk;
                    }
                }
                ListScreens.UpdateCount(_lblCount, _grid.Rows.Count);
                ListScreens.UpdateEmpty(_lblEmpty, _grid, _grid.Rows.Count);
                if (!_canUnlock)
                {
                    _btnUnlock.Enabled = false;
                }
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthLocks.Reload");
                Theme.ShowError("حدث خطأ أثناء تحميل أقفال الأشهر.");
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

        private static string ArMonthName(int month)
        {
            switch (month)
            {
                case 1: return "يناير";
                case 2: return "فبراير";
                case 3: return "مارس";
                case 4: return "أبريل";
                case 5: return "مايو";
                case 6: return "يونيو";
                case 7: return "يوليو";
                case 8: return "أغسطس";
                case 9: return "سبتمبر";
                case 10: return "أكتوبر";
                case 11: return "نوفمبر";
                case 12: return "ديسمبر";
                default: return month.ToString();
            }
        }
    }
}
