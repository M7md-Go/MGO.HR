using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using HR.BLL;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.UI.UI
{
    /// <summary>
    /// Leave request browser (rule 15): status/employee/date filters, request
    /// life-cycle (add, edit, approve, reject, POST, cancel-post) and a
    /// balance viewer. Approval and rejection are gated by "Leaves.Approve";
    /// posting (the final balance deduction of rule 13) is gated by
    /// "Leave.Post". All logic lives in LeaveBLL/LeaveWorkflowBLL.
    /// </summary>
    public class FrmLeaves : Form
    {
        private static readonly string[] StatusValues =
            new string[] { "", "Pending", "Approved", "Rejected", "Posted", "Cancelled" };

        private ComboBox _cboStatus;
        private TextBox _txtEmployee;
        private DateTimePicker _dtpFrom;
        private DateTimePicker _dtpTo;
        private ComboBox _cboSection;
        private ComboBox _cboJobTitle;
        private List<Section> _sections;
        private List<JobTitle> _jobTitles;
        private Button _btnRefresh;
        private Button _btnAdd;
        private Button _btnEdit;
        private Button _btnApprove;
        private Button _btnReject;
        private Button _btnLong;
        private Button _btnPost;
        private Button _btnCancelPost;
        private Button _btnLedger;
        private Button _btnEarlyReturn;
        private DataGridView _grid;
        private List<LeaveRequestView> _rows;
        private bool _loadingRows;
        private bool _pendingReload;
        private Label _lblCount;
        private Label _lblEmpty;

        public FrmLeaves()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied — RTL flow comes from the containers
            Text = "الإجازات";
            ClientSize = new Size(1050, 600);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "إدارة الإجازات — طلبات، اعتماد، وأرصدة";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 88;
            toolbar.BackColor = Theme.ToolbarColor;
            // FlowLayoutPanel: RTL=Yes (inherited from the form) already reverses the flow;
            // an explicit RightToLeft cancelled that reversal and rendered the bar left-to-right.
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = true;
            toolbar.Padding = new Padding(6, 8, 6, 4);

            _cboStatus = new ComboBox();
            _cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboStatus.Width = 110;
            List<string> statusLabels = new List<string>();
            statusLabels.Add("كل الحالات");
            statusLabels.Add("معلّق");
            statusLabels.Add("معتمد");
            statusLabels.Add("مرفوض");
            statusLabels.Add("مُرحَّل");
            statusLabels.Add("ملغى");
            foreach (string label in statusLabels)
            {
                _cboStatus.Items.Add(label);
            }
            _cboStatus.SelectedIndex = 0;
            _cboStatus.Margin = new Padding(3, 8, 3, 0);

            Label lblEmployee = new Label();
            lblEmployee.Text = "الموظف:";
            lblEmployee.AutoSize = true;
            lblEmployee.Margin = new Padding(3, 10, 3, 0);

            _txtEmployee = new TextBox();
            _txtEmployee.Width = 130;
            _txtEmployee.Margin = new Padding(3, 8, 3, 0);

            _dtpFrom = new DateTimePicker();
            _dtpFrom.Format = DateTimePickerFormat.Short;
            _dtpFrom.Width = 110;
            _dtpFrom.ShowCheckBox = true;
            _dtpFrom.Margin = new Padding(3, 8, 3, 0);
            _dtpFrom.Value = DateTime.Now.AddMonths(-1);

            _dtpTo = new DateTimePicker();
            _dtpTo.Format = DateTimePickerFormat.Short;
            _dtpTo.Width = 110;
            _dtpTo.ShowCheckBox = true;
            _dtpTo.Margin = new Padding(3, 8, 3, 0);
            _dtpTo.Value = DateTime.Now.AddMonths(1);

            // U2: Section/JobTitle filters over the same EmployeeDAL-backed
            // columns (LeavesView joins Employees) - ENT4a pattern generalized
            Label lblSection = new Label();
            lblSection.Text = "القسم/القطاع:";
            lblSection.AutoSize = true;
            lblSection.Margin = new Padding(3, 10, 3, 0);

            _cboSection = new ComboBox();
            _cboSection.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboSection.Width = 130;
            _cboSection.Margin = new Padding(3, 8, 3, 0);
            _cboSection.Items.Add("كل الأقسام");
            _sections = OrganizationBLL.Sections(null, false);
            foreach (Section section in _sections)
            {
                _cboSection.Items.Add(section.SectionName);
            }
            _cboSection.SelectedIndex = 0;

            Label lblJobTitle = new Label();
            lblJobTitle.Text = "المسمى:";
            lblJobTitle.AutoSize = true;
            lblJobTitle.Margin = new Padding(3, 10, 3, 0);

            _cboJobTitle = new ComboBox();
            _cboJobTitle.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboJobTitle.Width = 130;
            _cboJobTitle.Margin = new Padding(3, 8, 3, 0);
            _cboJobTitle.Items.Add("كل المسميات");
            _jobTitles = OrganizationBLL.JobTitles(false);
            foreach (JobTitle jobTitle in _jobTitles)
            {
                _cboJobTitle.Items.Add(jobTitle.TitleName);
            }
            _cboJobTitle.SelectedIndex = 0;
            _cboSection.SelectedIndexChanged += delegate { Reload(); };
            _cboJobTitle.SelectedIndexChanged += delegate { Reload(); };

            _btnRefresh = new Button();
            _btnRefresh.Text = "تحديث";
            Theme.StyleSecondaryButton(_btnRefresh); // phase 08: themed toolbar buttons
            _btnRefresh.Click += delegate { Reload(); };
            _txtEmployee.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    Reload();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            _btnAdd = new Button();
            _btnAdd.Text = "طلب إجازة";
            Theme.StyleSecondaryButton(_btnAdd); // phase 08: themed toolbar buttons
            _btnAdd.Click += delegate { OnAddClick(); };

            _btnEdit = new Button();
            _btnEdit.Text = "تعديل";
            Theme.StyleSecondaryButton(_btnEdit); // phase 08: themed toolbar buttons
            _btnEdit.Click += delegate { OnEditClick(); };

            _btnApprove = new Button();
            _btnApprove.Text = "اعتماد";
            Theme.StyleSecondaryButton(_btnApprove); // phase 08: themed toolbar buttons
            _btnApprove.Click += delegate { OnApproveClick(); };

            _btnReject = new Button();
            _btnReject.Text = "رفض";
            Theme.StyleSecondaryButton(_btnReject); // phase 08: themed toolbar buttons
            _btnReject.Click += delegate { OnRejectClick(); };

            _btnLong = new Button();
            _btnLong.Text = "إجازات طويلة";
            Theme.StyleSecondaryButton(_btnLong); // phase 08: themed toolbar buttons
            _btnLong.Click += delegate { OnLongLeavesClick(); };

            // rule 13: posting is the SEPARATE final step after approval -
            // approval records the decision, posting records the balance impact
            _btnPost = new Button();
            _btnPost.Text = "ترحيل";
            Theme.StyleSecondaryButton(_btnPost); // phase 08: themed toolbar buttons
            _btnPost.Click += delegate { OnPostClick(); };

            _btnCancelPost = new Button();
            _btnCancelPost.Text = "إلغاء الترحيل";
            Theme.StyleSecondaryButton(_btnCancelPost); // phase 08: themed toolbar buttons
            _btnCancelPost.Click += delegate { OnCancelPostClick(); };

            _btnLedger = new Button();
            _btnLedger.Text = "دفتر الحركات";
            Theme.StyleSecondaryButton(_btnLedger); // phase 08: themed toolbar buttons
            _btnLedger.Click += delegate { OnLedgerClick(); };

            // rule 15: early return / cutting a POSTED leave short
            _btnEarlyReturn = new Button();
            _btnEarlyReturn.Text = "عودة مبكرة";
            Theme.StyleSecondaryButton(_btnEarlyReturn); // phase 08: themed toolbar buttons
            _btnEarlyReturn.Click += delegate { OnEarlyReturnClick(); };

            toolbar.Controls.Add(_cboStatus);
            toolbar.Controls.Add(lblEmployee);
            toolbar.Controls.Add(_txtEmployee);
            toolbar.Controls.Add(_dtpFrom);
            toolbar.Controls.Add(_dtpTo);
            toolbar.Controls.Add(lblSection);
            toolbar.Controls.Add(_cboSection);
            toolbar.Controls.Add(lblJobTitle);
            toolbar.Controls.Add(_cboJobTitle);
            toolbar.Controls.Add(_btnRefresh);
            toolbar.Controls.Add(_btnAdd);
            toolbar.Controls.Add(_btnEdit);
            toolbar.Controls.Add(_btnApprove);
            toolbar.Controls.Add(_btnReject);
            toolbar.Controls.Add(_btnLong);
            toolbar.Controls.Add(_btnPost);
            toolbar.Controls.Add(_btnCancelPost);
            toolbar.Controls.Add(_btnLedger);
            toolbar.Controls.Add(_btnEarlyReturn);
            _lblCount = ListScreens.CreateCountLabel();
            toolbar.Controls.Add(_lblCount);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            Theme.StyleStatusColumn(_grid, "Status"); // status color pill (معلق/معتمد/مرفوض)
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.SelectionChanged += delegate { UpdateStatusIndicators(); };

            // approvals quick menu on the grid (mirror of the toolbar actions)
            ContextMenuStrip gridMenu = new ContextMenuStrip();
            gridMenu.RightToLeft = RightToLeft.Yes;
            gridMenu.Font = Theme.Font(9.5f);
            ToolStripMenuItem miApprove = new ToolStripMenuItem("اعتماد");
            miApprove.Click += delegate { OnApproveClick(); };
            ToolStripMenuItem miReject = new ToolStripMenuItem("رفض");
            miReject.Click += delegate { OnRejectClick(); };
            ToolStripMenuItem miPost = new ToolStripMenuItem("ترحيل");
            miPost.Click += delegate { OnPostClick(); };
            ToolStripMenuItem miCancelPost = new ToolStripMenuItem("إلغاء الترحيل");
            miCancelPost.Click += delegate { OnCancelPostClick(); };
            ToolStripMenuItem miEarlyReturn = new ToolStripMenuItem("عودة مبكرة");
            miEarlyReturn.Click += delegate { OnEarlyReturnClick(); };
            ToolStripMenuItem miOpen = new ToolStripMenuItem("فتح / عرض");
            miOpen.Click += delegate { OnEditClick(); };
            ToolStripMenuItem miPrint = new ToolStripMenuItem("طباعة");
            miPrint.Click += delegate { GridPrintHelper.Print(_grid, "قائمة طلبات الإجازات"); };
            gridMenu.Items.Add(miApprove);
            gridMenu.Items.Add(miReject);
            gridMenu.Items.Add(miPost);
            gridMenu.Items.Add(miCancelPost);
            gridMenu.Items.Add(miEarlyReturn);
            gridMenu.Items.Add(miOpen);
            gridMenu.Items.Add(new ToolStripSeparator());
            gridMenu.Items.Add(miPrint);
            _grid.ContextMenuStrip = gridMenu;

            _lblEmpty = ListScreens.CreateEmptyLabel("لا توجد طلبات إجازة مطابقة للفلاتر المحددة.");
            Controls.Add(_grid);
            Controls.Add(_lblEmpty);
            Controls.Add(toolbar);
            Controls.Add(header);

            _btnApprove.Enabled = AppContext.HasPermission("Leaves.Approve");
            _btnReject.Enabled = AppContext.HasPermission("Leaves.Approve");
            _btnPost.Enabled = AppContext.HasPermission("Leave.Post");
            _btnCancelPost.Enabled = AppContext.HasPermission("Leave.Post");
            _btnLedger.Enabled = AppContext.HasPermission("Leave.Post")
                || AppContext.HasPermission("Leaves.Adjust")
                || AppContext.HasPermission("Leaves.Approve")
                || AppContext.HasPermission("Leaves.Balances");
            _btnEarlyReturn.Enabled = AppContext.HasPermission("Leaves.EarlyReturn");
            Reload();
        }

        private LeaveRequestView SelectedRequest()
        {
            if (_grid.CurrentRow == null)
            {
                return null;
            }
            return _grid.CurrentRow.Tag as LeaveRequestView;
        }

        private void UpdateStatusIndicators()
        {
            LeaveRequestView request = SelectedRequest();
            if (request == null)
            {
                return;
            }
            if (request.Status == LeaveBLL.StatusApproved)
            {
                _grid.CurrentRow.DefaultCellStyle.BackColor = Theme.StatusOk;
            }
            else if (request.Status == LeaveWorkflowBLL.StatusPosted)
            {
                _grid.CurrentRow.DefaultCellStyle.BackColor = Theme.StatusOk;
            }
            else if (request.Status == LeaveBLL.StatusRejected)
            {
                _grid.CurrentRow.DefaultCellStyle.BackColor = Theme.StatusBad;
            }
            else if (request.Status == LeaveWorkflowBLL.StatusCancelled)
            {
                _grid.CurrentRow.DefaultCellStyle.BackColor = Color.Empty;
            }
            else
            {
                _grid.CurrentRow.DefaultCellStyle.BackColor = Theme.StatusWarn;
            }
        }

        private int? ResolveEmployee()
        {
            return EmployeeResolve.ToId(_txtEmployee.Text);
        }

        private int? SelectedSectionId()
        {
            if (_cboSection == null || _cboSection.SelectedIndex <= 0 ||
                _sections == null || _cboSection.SelectedIndex > _sections.Count)
            {
                return null;
            }
            return _sections[_cboSection.SelectedIndex - 1].SectionId;
        }

        private int? SelectedJobTitleId()
        {
            if (_cboJobTitle == null || _cboJobTitle.SelectedIndex <= 0 ||
                _jobTitles == null || _cboJobTitle.SelectedIndex > _jobTitles.Count)
            {
                return null;
            }
            return _jobTitles[_cboJobTitle.SelectedIndex - 1].JobTitleId;
        }

        private void Reload()
        {
            if (_loadingRows)
            {
                // Coalesce: a filter changed mid-load; the latest filter wins.
                _pendingReload = true;
                return;
            }
            string status;
            int? employeeId;
            DateTime? fromDate;
            DateTime? toDate;
            int? sectionId;
            int? jobTitleId;
            try
            {
                status = StatusValues[_cboStatus.SelectedIndex >= 0 ? _cboStatus.SelectedIndex : 0];
                employeeId = ResolveEmployee();
                fromDate = _dtpFrom.Checked ? (DateTime?)_dtpFrom.Value.Date : null;
                toDate = _dtpTo.Checked ? (DateTime?)_dtpTo.Value.Date : null;
                sectionId = SelectedSectionId();
                jobTitleId = SelectedJobTitleId();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
                return;
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeaves.Reload");
                Theme.ShowError("حدث خطأ أثناء تحميل طلبات الإجازة.");
                return;
            }

            // Phase 2 item 6.8-b: the search runs off the UI thread (FrmDashboard
            // 6.4 pattern); binding stays on the UI thread.
            _loadingRows = true;
            _btnRefresh.Enabled = false;
            UseWaitCursor = true;
            LeavesLoad load = new LeavesLoad();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    load.Rows = LeaveBLL.Search(status, employeeId, fromDate, toDate,
                        sectionId, jobTitleId);
                }
                catch (Exception error)
                {
                    load.Error = error;
                }
                if (IsDisposed || !IsHandleCreated)
                {
                    return;
                }
                BeginInvoke(new MethodInvoker(delegate { ApplyRows(load); }));
            });
        }

        /// <summary>UI-thread apply for the background leave search (6.8-b).</summary>
        private void ApplyRows(LeavesLoad load)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated)
                {
                    return;
                }
                _loadingRows = false;
                _btnRefresh.Enabled = true;
                UseWaitCursor = false;
                if (load.Error != null)
                {
                    BusinessException expected = load.Error as BusinessException;
                    if (expected != null)
                    {
                        Theme.ShowError(expected.Message);
                    }
                    else
                    {
                        Logger.LogError(load.Error, "FrmLeaves.Reload");
                        Theme.ShowError("حدث خطأ أثناء تحميل طلبات الإجازة.");
                    }
                }
                else
                {
                    _rows = load.Rows;
                    _grid.Columns.Clear();
                    _grid.Rows.Clear();

                    AddColumn("EmployeeCode", "الكود", 70);
                    AddColumn("EmployeeName", "الموظف", 160);
                    AddColumn("TypeName", "النوع", 100);
                    AddColumn("StartDate", "من", 90);
                    AddColumn("EndDate", "إلى", 90);
                    AddColumn("DaysCount", "الأيام", 60);
                    AddColumn("Status", "الحالة", 80);
                    AddColumn("ApprovedBy", "المُعتمِد", 80);
                    AddColumn("Reason", "السبب", 140);
                    AddColumn("RejectReason", "سبب الرفض", 140);

                    foreach (LeaveRequestView request in _rows)
                    {
                        int rowIndex = _grid.Rows.Add();
                        DataGridViewRow row = _grid.Rows[rowIndex];
                        row.Tag = request;
                        row.Cells["EmployeeCode"].Value = request.EmployeeCode;
                        row.Cells["EmployeeName"].Value = request.EmployeeName;
                        row.Cells["TypeName"].Value = request.TypeName;
                        row.Cells["StartDate"].Value = request.StartDate == null ? null :
                            request.StartDate.Value.ToString("yyyy-MM-dd");
                        row.Cells["EndDate"].Value = request.EndDate == null ? null :
                            request.EndDate.Value.ToString("yyyy-MM-dd");
                        row.Cells["DaysCount"].Value = request.DaysCount;
                        row.Cells["Status"].Value = TranslateStatus(request.Status);
                        row.Cells["ApprovedBy"].Value = UserNames.For(request.ApprovedBy);
                        row.Cells["Reason"].Value = request.Reason;
                        row.Cells["RejectReason"].Value = request.RejectReason;
                    }
                    ListScreens.UpdateCount(_lblCount, _grid.Rows.Count);
                    ListScreens.UpdateEmpty(_lblEmpty, _grid, _grid.Rows.Count);
                }
                if (_pendingReload)
                {
                    _pendingReload = false;
                    Reload();
                }
            }
            catch (ObjectDisposedException)
            {
                // The form closed while the search was in flight; nothing to update.
            }
        }

        /// <summary>Background search result handed to the UI thread (6.8-b).</summary>
        private sealed class LeavesLoad
        {
            internal List<LeaveRequestView> Rows;
            internal Exception Error;
        }

        private void OnAddClick()
        {
            FrmLeaveEdit dialog = new FrmLeaveEdit(null);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                Reload();
            }
        }

        private void OnEditClick()
        {
            LeaveRequestView request = SelectedRequest();
            if (request == null)
            {
                Theme.ShowInfo("اختر طلبًا من القائمة أولًا.");
                return;
            }
            if (request.Status == LeaveBLL.StatusApproved)
            {
                Theme.ShowError("لا يمكن تعديل طلب معتمد.");
                return;
            }
            if (request.Status == LeaveBLL.StatusRejected)
            {
                Theme.ShowError("لا يمكن تعديل طلب مرفوض — استخدم زر سبب الرفض.");
                return;
            }
            if (request.Status == LeaveWorkflowBLL.StatusPosted)
            {
                Theme.ShowError("لا يمكن تعديل طلب مُرحَّل — الخصم مسجّل في دفتر الحركات، استخدم إلغاء الترحيل.");
                return;
            }
            if (request.Status == LeaveWorkflowBLL.StatusCancelled)
            {
                Theme.ShowError("لا يمكن تعديل طلب ملغى.");
                return;
            }
            FrmLeaveEdit dialog = new FrmLeaveEdit(request.LeaveId);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                Reload();
            }
        }

        private void OnApproveClick()
        {
            LeaveRequestView request = SelectedRequest();
            if (request == null)
            {
                Theme.ShowInfo("اختر طلبًا من القائمة أولًا.");
                return;
            }
            if (!Theme.Confirm("اعتماد إجازة الموظف " + request.EmployeeName +
                " من " + request.StartDate.Value.ToString("yyyy-MM-dd") +
                " إلى " + request.EndDate.Value.ToString("yyyy-MM-dd") + "؟"))
            {
                return;
            }
            try
            {
                LeaveBLL.Approve(request.LeaveId);
                // rule 13: approval records the decision; the balance
                // deduction happens only at posting
                Theme.ShowInfo("تم اعتماد الإجازة — الخصم النهائي من الرصيد يتم عند الترحيل.");
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeaves.OnApproveClick");
                Theme.ShowError("حدث خطأ أثناء اعتماد الإجازة.");
            }
        }

        private void OnRejectClick()
        {
            LeaveRequestView request = SelectedRequest();
            if (request == null)
            {
                Theme.ShowInfo("اختر طلبًا من القائمة أولاً.");
                return;
            }
            if (request.Status == LeaveBLL.StatusApproved)
            {
                Theme.ShowError("لا يمكن رفض طلب معتمد.");
                return;
            }
            if (request.Status == LeaveBLL.StatusPending)
            {
                if (!Theme.Confirm("رفض طلب إجازة الموظف " + request.EmployeeName + "؟"))
                {
                    return;
                }
                FrmRejectReason dialog = new FrmRejectReason("سبب رفض طلب الإجازة", null);
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                try
                {
                    LeaveBLL.Reject(request.LeaveId, dialog.ReasonText);
                    Theme.ShowInfo("تم رفض الطلب.");
                    Reload();
                }
                catch (BusinessException expected)
                {
                    Theme.ShowError(expected.Message);
                }
                catch (Exception unexpected)
                {
                    Logger.LogError(unexpected, "FrmLeaves.OnRejectClick");
                    Theme.ShowError("حدث خطأ أثناء رفض طلب الإجازة.");
                }
                return;
            }
            if (request.Status == LeaveBLL.StatusRejected)
            {
                FrmRejectReason dialog = new FrmRejectReason("تحديث سبب الرفض", request.RejectReason);
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                try
                {
                    LeaveBLL.SetRejectReason(request.LeaveId, dialog.ReasonText);
                    Theme.ShowInfo("تم تحديث سبب الرفض.");
                    Reload();
                }
                catch (BusinessException expected)
                {
                    Theme.ShowError(expected.Message);
                }
                catch (Exception unexpected)
                {
                    Logger.LogError(unexpected, "FrmLeaves.OnRejectClick");
                    Theme.ShowError("حدث خطأ أثناء تحديث سبب الرفض.");
                }
            }
        }

        private void OnPostClick()
        {
            LeaveRequestView request = SelectedRequest();
            if (request == null)
            {
                Theme.ShowInfo("اختر طلبًا من القائمة أولًا.");
                return;
            }
            if (request.Status != LeaveBLL.StatusApproved)
            {
                Theme.ShowError("الترحيل متاح للطلبات المعتمدة فقط — الاعتماد أولًا ثم الخصم النهائي عند الترحيل.");
                return;
            }
            if (!Theme.Confirm("ترحيل إجازة الموظف " + request.EmployeeName +
                " وخصم " + request.DaysCount + " يوم من الرصيد نهائيًا؟"))
            {
                return;
            }
            try
            {
                LeaveWorkflowBLL.PostLeave(request.LeaveId);
                Theme.ShowInfo("تم ترحيل الطلب وتسجيل الخصم في دفتر الحركات.");
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeaves.OnPostClick");
                Theme.ShowError("حدث خطأ أثناء ترحيل طلب الإجازة.");
            }
        }

        private void OnCancelPostClick()
        {
            LeaveRequestView request = SelectedRequest();
            if (request == null)
            {
                Theme.ShowInfo("اختر طلبًا من القائمة أولًا.");
                return;
            }
            if (request.Status != LeaveWorkflowBLL.StatusPosted)
            {
                Theme.ShowError("إلغاء الترحيل متاح للطلبات المُرحَّلة فقط.");
                return;
            }
            FrmRejectReason dialog = new FrmRejectReason("سبب إلغاء الترحيل", null);
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }
            if (!Theme.Confirm("إلغاء طلب الإجازة المُرحَّل للموظف " + request.EmployeeName +
                "؟ ستُسجَّل حركة عكسية تُعيد الأيام إلى الرصيد ويبقى سجل الخصم الأصلي محفوظًا."))
            {
                return;
            }
            try
            {
                LeaveWorkflowBLL.CancelPosted(request.LeaveId, dialog.ReasonText);
                Theme.ShowInfo("تم إلغاء الترحيل عبر حركة عكسية في دفتر الحركات.");
                Reload();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLeaves.OnCancelPostClick");
                Theme.ShowError("حدث خطأ أثناء إلغاء ترحيل طلب الإجازة.");
            }
        }

        private void OnEarlyReturnClick()
        {
            LeaveRequestView request = SelectedRequest();
            if (request == null)
            {
                Theme.ShowInfo("\u0627\u062e\u062a\u0631 \u0637\u0644\u0628\u064b\u0627 \u0645\u0646 \u0627\u0644\u0642\u0627\u0626\u0645\u0629 \u0623\u0648\u0644\u064b\u0627.");
                return;
            }
            if (request.Status != LeaveWorkflowBLL.StatusPosted)
            {
                Theme.ShowError("\u0627\u0644\u0639\u0648\u062f\u0629 \u0627\u0644\u0645\u0628\u0643\u0631\u0629 \u0645\u062a\u0627\u062d\u0629 \u0644\u0644\u0637\u0644\u0628\u0627\u062a \u0627\u0644\u0645\u064f\u0631\u062d\u064e\u0651\u0644\u0629 \u0641\u0642\u0637.");
                return;
            }
            FrmEarlyReturn dialog = new FrmEarlyReturn(request);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                Reload();
            }
        }

        private void OnLedgerClick()
        {
            LeaveRequestView request = SelectedRequest();
            FrmLeaveLedger dialog = new FrmLeaveLedger(
                request == null ? null : (int?)request.EmployeeId,
                request == null ? null : request.EmployeeName);
            dialog.ShowDialog(this);
        }

        private void OnLongLeavesClick()
        {
            FrmLongLeaves dialog = new FrmLongLeaves();
            dialog.ShowDialog(this);
        }

        private static string TranslateStatus(string status)
        {
            if (status == LeaveBLL.StatusApproved)
            {
                return "معتمد";
            }
            if (status == LeaveBLL.StatusRejected)
            {
                return "مرفوض";
            }
            if (status == LeaveBLL.StatusPending)
            {
                return "معلّق";
            }
            if (status == LeaveWorkflowBLL.StatusPosted)
            {
                return "مُرحَّل";
            }
            if (status == LeaveWorkflowBLL.StatusCancelled)
            {
                return "ملغى";
            }
            return status;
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
