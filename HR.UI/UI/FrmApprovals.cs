using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;
using AppContext = HR.Helpers.AppContext;

namespace HR.UI.UI
{
    /// <summary>
    /// Approval workspace (GAPS 7.2 item 2, owner-approved): a single read-only
    /// view of every pending approval item across the seven operational sources
    /// (leaves, missions, schedule changes, overtime, attendance adjustments,
    /// leave permissions, early returns). Fingerprint devices are excluded on
    /// purpose: device administration is monitoring/maintenance, not an approval
    /// decision. The workspace is convenience only (master prompt rule 11):
    /// double-click opens the owning module where the BLL re-checks the same
    /// permission keys on the actual approve action.
    /// </summary>
    public class FrmApprovals : Form
    {
        private class ApprovalSource
        {
            public string ModuleId;
            public string Name;
            public string[] Perms;

            public ApprovalSource(string moduleId, string name, string[] perms)
            {
                ModuleId = moduleId;
                Name = name;
                Perms = perms;
            }
        }

        private readonly FrmMain _main;
        private readonly List<ApprovalSource> _sources;
        private ComboBox _cboSource;
        private DataGridView _grid;
        private Label _lblEmpty;
        private Label _lblCount;
        /// <summary>Loaded rows for the current view; each entry carries its
        /// owning source index (boxed int in the row Tag as well).</summary>
        private List<object[]> _rows;
        private List<int> _rowSources;

        public FrmApprovals(FrmMain main)
        {
            _main = main;
            _sources = new List<ApprovalSource>();
            _sources.Add(new ApprovalSource("leaves", "الإجازات",
                new string[] { "Leaves.Approve", "Leave.Create", "Leaves.Edit" }));
            _sources.Add(new ApprovalSource("missions", "المأموريات",
                new string[] { "Missions.Approve", "Mission.Create" }));
            _sources.Add(new ApprovalSource("schedchanges", "طلبات تغيير الجدول",
                new string[] { "Schedule.Edit", "Schedule.Approve", "Schedule.Unlock" }));
            _sources.Add(new ApprovalSource("overtime", "الساعات الإضافية",
                new string[] { "Attendance.Overtime", "Overtime.Approve", "Attendance.Edit", "Reports.View" }));
            _sources.Add(new ApprovalSource("adjustments", "تصحيحات الحضور",
                new string[] { "Attendance.Edit", "Attendance.ApproveAdjust", "Reports.View" }));
            _sources.Add(new ApprovalSource("leavepermissions", "أذونات الإجازات",
                new string[] { "Leaves.Permissions", "Leaves.Approve" }));
            _sources.Add(new ApprovalSource("leaves", "العودة المبكرة من الإجازات",
                new string[] { "Leaves.Approve", "Leave.Create", "Leaves.Edit" }));

            _rows = new List<object[]>();
            _rowSources = new List<int>();

            Theme.Apply(this, false); // MDI child: mirrored layout is not applied — RTL flow comes from the containers
            Text = "مساحة الاعتماد";
            ClientSize = new Size(900, 540);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "مساحة الاعتماد — كل البنود المعلّقة في مكان واحد";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 56;
            toolbar.BackColor = Theme.ToolbarColor;
            // FlowLayoutPanel: RTL=Yes (inherited from the form) already reverses the flow;
            // an explicit RightToLeft cancelled that reversal and rendered the bar left-to-right.
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = false;
            toolbar.Padding = new Padding(6, 10, 6, 4);

            Label lblSource = new Label();
            lblSource.Text = "المصدر:";
            lblSource.AutoSize = true;
            lblSource.Margin = new Padding(3, 12, 3, 0);
            toolbar.Controls.Add(lblSource);

            _cboSource = new ComboBox();
            _cboSource.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboSource.Width = 240;
            _cboSource.Items.Add("كل المسارات (ملخص)");
            foreach (ApprovalSource source in _sources)
            {
                if (AppContext.HasAnyPermission(source.Perms))
                {
                    _cboSource.Items.Add(source.Name);
                }
            }
            _cboSource.SelectedIndex = 0;
            _cboSource.SelectedIndexChanged += delegate { Reload(); };
            toolbar.Controls.Add(_cboSource);

            Button btnRefresh = new Button();
            btnRefresh.Text = "تحديث";
            btnRefresh.Height = 30;
            btnRefresh.Width = 90;
            btnRefresh.Click += delegate { Reload(); };
            Theme.StyleSecondaryButton(btnRefresh);
            toolbar.Controls.Add(btnRefresh);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.ColumnHeadersVisible = true;
            _grid.AutoGenerateColumns = false;
            _grid.CellFormatting += delegate(object sender, DataGridViewCellFormattingEventArgs args)
            {
                if (args.RowIndex < 0)
                {
                    return;
                }
                args.CellStyle.BackColor = Theme.RowWarnBackground;
                args.CellStyle.ForeColor = Theme.StatusWarn;
            };
            _grid.CellDoubleClick += delegate { OpenTarget(); };

            _lblEmpty = new Label();
            _lblEmpty.Text = "لا توجد بنود معلّقة حاليًا — كل الاعتمادات مكتملة";
            _lblEmpty.Dock = DockStyle.Fill;
            _lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
            _lblEmpty.ForeColor = Theme.HeaderTextColor;
            _lblEmpty.Font = Theme.Font(11f);
            _lblEmpty.Visible = false;

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Controls.Add(_grid);
            body.Controls.Add(_lblEmpty);

            Controls.Add(body);
            Controls.Add(toolbar);
            Controls.Add(header);

            Shown += delegate { Reload(); };
        }

        /// <summary>Selected source index, or -1 for the all-sources summary.</summary>
        private int SelectedSource()
        {
            if (_cboSource == null || _cboSource.SelectedIndex <= 0)
            {
                return -1;
            }
            int visible = 0;
            for (int i = 0; i < _sources.Count; i++)
            {
                if (AppContext.HasAnyPermission(_sources[i].Perms))
                {
                    if (visible + 1 == _cboSource.SelectedIndex)
                    {
                        return i;
                    }
                    visible++;
                }
            }
            return -1;
        }

        private void BuildColumns(string[] headers, int[] weights)
        {
            _grid.Columns.Clear();
            for (int i = 0; i < headers.Length; i++)
            {
                DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
                col.Name = "C" + i;
                col.HeaderText = headers[i];
                col.FillWeight = weights[i];
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                _grid.Columns.Add(col);
            }
        }

        private void Reload()
        {
            _rows = new List<object[]>();
            _rowSources = new List<int>();
            if (IsDisposed || _grid == null || _grid.IsDisposed)
            {
                return;
            }
            int selected = SelectedSource();
            if (selected < 0)
            {
                BuildColumns(new string[] { "المسار", "البنود المعلّقة" }, new int[] { 70, 30 });
                for (int i = 0; i < _sources.Count; i++)
                {
                    if (!AppContext.HasAnyPermission(_sources[i].Perms))
                    {
                        continue;
                    }
                    List<object[]> items = LoadSource(i);
                    _rows.Add(new object[] { _sources[i].Name, items.Count.ToString() });
                    _rowSources.Add(i);
                }
            }
            else
            {
                List<object[]> items = LoadSource(selected);
                foreach (object[] item in items)
                {
                    _rows.Add(item);
                    _rowSources.Add(selected);
                }
            }
            _grid.Rows.Clear();
            foreach (object[] row in _rows)
            {
                int index = _grid.Rows.Add(row);
                _grid.Rows[index].Tag = _rowSources[_grid.Rows.Count - 1];
            }
            ListScreens.UpdateCount(_lblCount, _grid.Rows.Count);
            _lblEmpty.Visible = _rows.Count == 0;
            _grid.Visible = _rows.Count > 0;
        }

        /// <summary>Loads one source through its guarded BLL read; a failing
        /// source is hidden (counted as zero) instead of breaking the workspace.</summary>
        private List<object[]> LoadSource(int index)
        {
            List<object[]> items = new List<object[]>();
            try
            {
                switch (index)
                {
                    case 0:
                        foreach (LeaveRequestView r in LeaveBLL.Search(LeaveBLL.StatusPending, null, null, null))
                        {
                            items.Add(new object[]
                            {
                                r.EmployeeCode, r.EmployeeName, r.TypeName,
                                DateText(r.StartDate), DateText(r.EndDate),
                                r.DaysCount == null ? "" : r.DaysCount.Value.ToString("0.#")
                            });
                        }
                        break;
                    case 1:
                        foreach (MissionView r in MissionBLL.Search(MissionBLL.StatusPending, null, null, null))
                        {
                            items.Add(new object[]
                            {
                                r.EmployeeCode, r.EmployeeName,
                                DateText(r.StartDate), DateText(r.EndDate), r.Location
                            });
                        }
                        break;
                    case 2:
                        foreach (ScheduleChangeRequest r in ScheduleChangeBLL.List(ScheduleChangeBLL.StatusPending))
                        {
                            items.Add(new object[]
                            {
                                r.YearVal.ToString() + "-" + r.MonthVal.ToString("00"),
                                r.Reason, r.RequestedBy == null ? "" : r.RequestedBy.Value.ToString()
                            });
                        }
                        break;
                    case 3:
                        foreach (OvertimeView r in OvertimeBLL.Search(null, null, null, OvertimeBLL.StatusPending))
                        {
                            items.Add(new object[]
                            {
                                r.EmployeeCode, r.EmployeeName, DateText(r.OtDate),
                                r.EffectiveMinutes == null ? "" : r.EffectiveMinutes.Value.ToString()
                            });
                        }
                        break;
                    case 4:
                        foreach (AttendanceAdjustmentView r in AttendanceAdjustmentBLL.Browse(
                            AttendanceAdjustmentBLL.StatusPending, null, null, null))
                        {
                            items.Add(new object[]
                            {
                                r.EmployeeCode, r.EmployeeName, DateText(r.AttDate),
                                r.AdjustmentType, r.NewInTime, r.NewOutTime
                            });
                        }
                        break;
                    case 5:
                        foreach (LeavePermission r in LeavePermissionBLL.List(null, null, null))
                        {
                            if (!string.Equals(r.Status, LeavePermissionBLL.StatusPending, StringComparison.Ordinal))
                            {
                                continue;
                            }
                            items.Add(new object[]
                            {
                                r.EmployeeName, DateText(r.PermissionDate),
                                r.Hours == null ? "" : r.Hours.Value.ToString("0.#"), r.Reason
                            });
                        }
                        break;
                    default:
                        foreach (LeaveEarlyReturn r in EarlyReturnBLL.List(null, null))
                        {
                            if (r.ApprovedBy != null)
                            {
                                continue;
                            }
                            items.Add(new object[]
                            {
                                r.LeaveId == null ? "" : r.LeaveId.Value.ToString(),
                                DateText(r.ActualReturnDate), DateText(r.ExpectedEndDate), r.Reason
                            });
                        }
                        break;
                }
            }
            catch (Exception error)
            {
                // A failing source is hidden, never breaks the workspace (rule: read-only
                // convenience view) - the technical cause is logged for diagnosis.
                Logger.LogError(error, "FrmApprovals.LoadSource");
            }
            return items;
        }

        private static string DateText(DateTime? value)
        {
            return value == null ? "" : value.Value.ToString("yyyy-MM-dd");
        }

        private void OpenTarget()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Tag == null)
            {
                return;
            }
            if (_cboSource != null && _cboSource.SelectedIndex <= 0)
            {
                // Summary mode: drill into the double-clicked source.
                _cboSource.SelectedIndex = VisibleIndexOf((int)_grid.CurrentRow.Tag);
                return;
            }
            int sourceIndex = (int)_grid.CurrentRow.Tag;
            if (_main == null)
            {
                return;
            }
            // Rule 11: this click is convenience only — the target BLL re-checks
            // the permission keys on the actual approve/reject action.
            _main.OpenModule(_sources[sourceIndex].ModuleId);
        }

        private int VisibleIndexOf(int sourceIndex)
        {
            int visible = 1;
            for (int i = 0; i < _sources.Count; i++)
            {
                if (i == sourceIndex)
                {
                    return visible;
                }
                if (AppContext.HasAnyPermission(_sources[i].Perms))
                {
                    visible++;
                }
            }
            return 0;
        }
    }
}
