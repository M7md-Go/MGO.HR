#if DEBUG
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// ModernTime UI Preview Studio (DEBUG-only). Launched with /preview in the
    /// Debug configuration; never compiled into Release builds (whole file is
    /// #if DEBUG) and fully excluded from production runs.
    ///
    /// Tabs:
    ///   1. Screens   - open any previewable screen, optionally resized to a
    ///                  target resolution, mirrored RTL on/off, two instances
    ///                  side by side (before/after harness), PNG capture and a
    ///                  conservative layout diagnostics scan.
    ///   2. Components - live gallery built from the real Theme/UiComponents/
    ///                  ListScreens APIs (no mock-ups).
    ///
    /// Theme selector is intentionally a label: Light is the only implemented
    /// theme (Dark deferred by owner decision).
    /// </summary>
    internal class FrmPreviewHost : Form
    {
        private class PreviewItem
        {
            public string Id;
            public string Label;

            public PreviewItem(string id, string label)
            {
                Id = id;
                Label = label;
            }

            public override string ToString()
            {
                return Label;
            }
        }

        private class ResolutionItem
        {
            public int Width;
            public int Height;
            public string Label;

            public ResolutionItem(int width, int height, string label)
            {
                Width = width;
                Height = height;
                Label = label;
            }

            public override string ToString()
            {
                return Label;
            }
        }

        private ComboBox _combo;
        private ComboBox _cboResolution;
        private CheckBox _chkRtl;
        private readonly List<Form> _openPreviews = new List<Form>();

        public FrmPreviewHost()
        {
            Theme.Apply(this);
            Text = "ModernTime UI Preview Studio (DEBUG)";
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(820, 560);
            Theme.ApplyMinimumSize(this);

            TabControl tabs = new TabControl();
            tabs.SetBounds(10, 10, 784, 500);
            tabs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Theme.StyleTabs(tabs);

            TabPage screensPage = new TabPage("الشاشات");
            BuildScreensTab(screensPage);
            tabs.TabPages.Add(screensPage);

            TabPage componentsPage = new TabPage("معرض المكونات");
            BuildComponentsTab(componentsPage);
            tabs.TabPages.Add(componentsPage);

            Controls.Add(tabs);
            FormClosing += OnHostClosing;
        }

        // --------------------------------------------------------------
        // Tab 1: screens
        // --------------------------------------------------------------

        private void BuildScreensTab(TabPage page)
        {
            Label caption = new Label();
            caption.Text = "اختر الشاشة ثم اضغط عرض:";
            caption.SetBounds(20, 16, 380, 22);
            caption.TextAlign = ContentAlignment.MiddleRight;
            page.Controls.Add(caption);

            _combo = new ComboBox();
            _combo.DropDownStyle = ComboBoxStyle.DropDownList;
            _combo.SetBounds(20, 44, 380, 26);
            BuildItems();
            page.Controls.Add(_combo);

            Label resCaption = new Label();
            resCaption.Text = "حجم العرض:";
            resCaption.SetBounds(20, 84, 380, 22);
            resCaption.TextAlign = ContentAlignment.MiddleRight;
            page.Controls.Add(resCaption);

            _cboResolution = new ComboBox();
            _cboResolution.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboResolution.SetBounds(20, 112, 380, 26);
            _cboResolution.Items.Add(new ResolutionItem(0, 0, "افتراضي (حجم التصميم)"));
            _cboResolution.Items.Add(new ResolutionItem(1920, 1040, "1920×1080"));
            _cboResolution.Items.Add(new ResolutionItem(1600, 860, "1600×900"));
            _cboResolution.Items.Add(new ResolutionItem(1366, 728, "1366×768"));
            _cboResolution.Items.Add(new ResolutionItem(1280, 680, "1280×720"));
            _cboResolution.Items.Add(new ResolutionItem(1024, 728, "1024×768"));
            _cboResolution.SelectedIndex = 0;
            page.Controls.Add(_cboResolution);

            _chkRtl = new CheckBox();
            _chkRtl.Text = "تخطيط RTL معكوس (RightToLeftLayout) — الافتراضي";
            _chkRtl.SetBounds(20, 148, 380, 24);
            _chkRtl.Checked = true;
            page.Controls.Add(_chkRtl);

            Label themeCaption = new Label();
            themeCaption.Text = "المظهر: Light (المعتمد) — Dark مؤجل بقرار المالك";
            themeCaption.SetBounds(20, 180, 380, 22);
            themeCaption.TextAlign = ContentAlignment.MiddleRight;
            themeCaption.ForeColor = Theme.MutedTextColor;
            themeCaption.Font = Theme.SmallFont();
            page.Controls.Add(themeCaption);

            Button show = new Button();
            show.Text = "عرض";
            show.SetBounds(245, 218, 155, 34);
            show.Click += OnShowClick;
            Theme.StylePrimaryButton(show);
            page.Controls.Add(show);

            Button compare = new Button();
            compare.Text = "مقارنة (نسختان)";
            compare.SetBounds(20, 218, 155, 34);
            compare.Click += OnCompareClick;
            Theme.StyleSecondaryButton(compare);
            page.Controls.Add(compare);

            Button capture = new Button();
            capture.Text = "التقاط صورة PNG";
            capture.SetBounds(245, 262, 155, 34);
            capture.Click += OnCaptureClick;
            Theme.StyleSecondaryButton(capture);
            page.Controls.Add(capture);

            Button diagnostics = new Button();
            diagnostics.Text = "تشخيص التخطيط";
            diagnostics.SetBounds(20, 262, 155, 34);
            diagnostics.Click += OnDiagnosticsClick;
            Theme.StyleSecondaryButton(diagnostics);
            page.Controls.Add(diagnostics);

            Button closeAll = new Button();
            closeAll.Text = "إغلاق المعروض";
            closeAll.SetBounds(20, 306, 380, 34);
            closeAll.Click += delegate { CloseAllPreviews(); };
            Theme.StyleDangerButton(closeAll);
            page.Controls.Add(closeAll);

            Label note = new Label();
            note.Text = "ملاحظة: التقاط الصور للنوافذ المعكوسة قد يظهر معكوسًا في الملف.";
            note.SetBounds(20, 352, 380, 40);
            note.TextAlign = ContentAlignment.TopRight;
            note.ForeColor = Theme.MutedTextColor;
            note.Font = Theme.SmallFont();
            page.Controls.Add(note);
        }

        private void BuildItems()
        {
            foreach (KeyValuePair<string, string> pair in ScreenList())
            {
                _combo.Items.Add(new PreviewItem(pair.Key, pair.Value));
            }
            if (_combo.Items.Count > 0)
            {
                _combo.SelectedIndex = 0;
            }
        }

        /// <summary>Previewable screens (id, Arabic label). Shared with the
        /// DEBUG-only VisualTestRunner so both tools stay in sync.</summary>
        internal static List<KeyValuePair<string, string>> ScreenList()
        {
            List<KeyValuePair<string, string>> items = new List<KeyValuePair<string, string>>();
            items.Add(new KeyValuePair<string, string>("dashboard", "لوحة التحكم"));
            items.Add(new KeyValuePair<string, string>("employees", "الموظفون"));
            items.Add(new KeyValuePair<string, string>("employeeEdit", "نافذة إدخال موظف (إضافة)"));
            items.Add(new KeyValuePair<string, string>("org", "الهيكل التنظيمي"));
            items.Add(new KeyValuePair<string, string>("shifts", "الورديات"));
            items.Add(new KeyValuePair<string, string>("shiftEdit", "نافذة إدخال وردية (إضافة)"));
            items.Add(new KeyValuePair<string, string>("monthly", "الجدول الشهري"));
            items.Add(new KeyValuePair<string, string>("attengine", "محرك الحضور"));
            items.Add(new KeyValuePair<string, string>("devices", "البصمة والحضور"));
            items.Add(new KeyValuePair<string, string>("deviceEdit", "نافذة إدخال جهاز (إضافة)"));
            items.Add(new KeyValuePair<string, string>("fingerprintLogs", "سجل البصمات الخام"));
            items.Add(new KeyValuePair<string, string>("leaves", "الإجازات"));
            items.Add(new KeyValuePair<string, string>("leaveEdit", "نافذة إدخال إجازة (إضافة)"));
            items.Add(new KeyValuePair<string, string>("leaveBalances", "أرصدة الإجازات"));
            items.Add(new KeyValuePair<string, string>("missions", "المأموريات"));
            items.Add(new KeyValuePair<string, string>("missionEdit", "نافذة إدخال مأمورية (إضافة)"));
            items.Add(new KeyValuePair<string, string>("penalties", "الجزاءات"));
            items.Add(new KeyValuePair<string, string>("penaltyEdit", "نافذة إدخال جزاء (إضافة)"));
            items.Add(new KeyValuePair<string, string>("reports", "التقارير"));
            items.Add(new KeyValuePair<string, string>("users", "المستخدمون والصلاحيات"));
            items.Add(new KeyValuePair<string, string>("permissions", "تفويض الصلاحيات"));
            items.Add(new KeyValuePair<string, string>("audit", "سجل العمليات"));
            items.Add(new KeyValuePair<string, string>("logins", "سجل الدخول"));
            items.Add(new KeyValuePair<string, string>("backup", "النسخ الاحتياطي"));
            items.Add(new KeyValuePair<string, string>("archive", "الأرشفة"));
            items.Add(new KeyValuePair<string, string>("settings", "الإعدادات"));
            return items;
        }

        private void OnShowClick(object sender, EventArgs args)
        {
            OpenPreview(false);
        }

        private void OnCompareClick(object sender, EventArgs args)
        {
            OpenPreview(true);
        }

        /// <summary>Opens the selected screen with the studio settings applied
        /// (RTL toggle + resolution override before the handle exists). With
        /// compare=true two instances open in a cascade so a redesigned screen
        /// can be visually compared with its previous build.</summary>
        private void OpenPreview(bool compare)
        {
            try
            {
                PreviewItem selected = _combo.SelectedItem as PreviewItem;
                if (selected == null)
                {
                    return;
                }
                int instances = compare ? 2 : 1;
                for (int i = 0; i < instances; i++)
                {
                    Form form = CreateForm(selected.Id);
                    if (form == null)
                    {
                        Theme.ShowInfo("هذه النافذة تتطلب سياقًا حقيقيًا لا يمكن معاينتها.");
                        return;
                    }
                    ApplyPreviewSettings(form, i);
                    form.FormClosed += delegate { _openPreviews.Remove(form); };
                    _openPreviews.Add(form);
                    form.Show(this);
                }
            }
            catch (Exception previewError)
            {
                Logger.LogError(previewError, "FrmPreviewHost.OnShowClick");
                Theme.ShowError("تعذر عرض هذه النافذة في وضع المعاينة. راجع السجلات.");
            }
        }

        private void ApplyPreviewSettings(Form form, int cascadeIndex)
        {
            // Set before Show(): RightToLeftLayout needs a handle reset otherwise.
            form.RightToLeftLayout = _chkRtl.Checked;
            ResolutionItem resolution = _cboResolution.SelectedItem as ResolutionItem;
            if (resolution != null && resolution.Width > 0)
            {
                // Phase-03 contract: screens carry MinimumSize = design size, so
                // a smaller target is silently clamped — the diagnostics scan
                // reports the effective size instead of pretending success.
                form.ClientSize = new Size(resolution.Width, resolution.Height);
            }
            if (cascadeIndex > 0)
            {
                Rectangle work = Screen.PrimaryScreen.WorkingArea;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(work.Left + 30 * cascadeIndex, work.Top + 30 * cascadeIndex);
            }
        }

        /// <summary>Builds a fresh instance of a previewable screen. Static so
        /// the DEBUG-only VisualTestRunner can reuse the same factory.</summary>
        internal static Form CreateForm(string id)
        {
            switch (id)
            {
                case "dashboard": return new FrmDashboard();
                case "employees": return new FrmEmployees();
                case "employeeEdit": return new FrmEmployeeEdit(null);
                case "org": return new FrmLookupManager();
                case "shifts": return new FrmShifts();
                case "shiftEdit": return new FrmShiftEdit(null);
                case "monthly": return new FrmMonthlySchedule();
                case "attengine": return new FrmAttendanceCalc();
                case "devices": return new FrmDevices();
                case "deviceEdit": return new FrmDeviceEdit(null);
                case "fingerprintLogs": return new FrmFingerprintLogs();
                case "leaves": return new FrmLeaves();
                case "leaveEdit": return new FrmLeaveEdit(null);
                case "leaveBalances": return new FrmLeaveBalances(null);
                case "missions": return new FrmMissions();
                case "missionEdit": return new FrmMissionEdit(null);
                case "penalties": return new FrmPenalties();
                case "penaltyEdit": return new FrmPenaltyEdit(null);
                case "reports": return new FrmReports();
                case "users": return new FrmUsers();
                case "permissions": return new FrmPermissions();
                case "audit": return new FrmAuditLog();
                case "logins": return new FrmLoginHistory();
                case "backup": return new FrmBackupRestore();
                case "archive": return new FrmArchive();
                case "settings": return new FrmSettings();
                default: return null;
            }
        }

        /// <summary>Captures every open preview window to PNG under
        /// bin/Debug/PreviewShots using DrawToBitmap (real rendering, not
        /// mock-ups). Mirrored RTL windows may capture mirrored content.</summary>
        private void OnCaptureClick(object sender, EventArgs args)
        {
            if (_openPreviews.Count == 0)
            {
                Theme.ShowInfo("لا توجد نوافذ معروضة للالتقاط.");
                return;
            }
            try
            {
                string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PreviewShots");
                Directory.CreateDirectory(directory);
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                int saved = 0;
                foreach (Form form in _openPreviews)
                {
                    if (form.IsDisposed || form.Width < 1 || form.Height < 1)
                    {
                        continue;
                    }
                    using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                        string name = "preview_" + stamp + "_" + saved + ".png";
                        bitmap.Save(Path.Combine(directory, name), ImageFormat.Png);
                        saved++;
                    }
                }
                Theme.ShowInfo("تم حفظ " + saved + " صورة في:\n" + directory);
            }
            catch (Exception captureError)
            {
                Logger.LogError(captureError, "FrmPreviewHost.OnCaptureClick");
                Theme.ShowError("تعذر حفظ الصور. راجع السجلات.");
            }
        }

        /// <summary>Conservative layout diagnostics on every open preview:
        /// visible controls outside their parent client area, and zero-size
        /// controls. Overlap detection is intentionally omitted (docked/RTL
        /// layouts produce false positives); visual overlap review stays with
        /// the captured screenshots.</summary>
        private void OnDiagnosticsClick(object sender, EventArgs args)
        {
            if (_openPreviews.Count == 0)
            {
                Theme.ShowInfo("لا توجد نوافذ معروضة للتشخيص.");
                return;
            }
            List<string> issues = new List<string>();
            foreach (Form form in _openPreviews)
            {
                if (form.IsDisposed)
                {
                    continue;
                }
                ScanTree(form, form.Text, issues);
            }
            ShowDiagnosticsResult(issues);
        }

        private void ScanTree(Control root, string path, List<string> issues)
        {
            foreach (Control child in root.Controls)
            {
                if (!child.Visible)
                {
                    continue;
                }
                Rectangle parent = root.ClientRectangle;
                Rectangle bounds = child.Bounds;
                if (bounds.X < -1 || bounds.Y < -1 ||
                    bounds.Right > parent.Width + 1 || bounds.Bottom > parent.Height + 1)
                {
                    issues.Add(path + " ← «" + Describe(child) + "» خارج حدود الحاوية: " +
                               bounds.ToString() + " ضمن " + parent.Width + "×" + parent.Height);
                }
                if (child.Width <= 0 || child.Height <= 0)
                {
                    issues.Add(path + " ← «" + Describe(child) + "» بحجم صفري");
                }
                ScanTree(child, path + " ← " + Describe(child), issues);
            }
        }

        private string Describe(Control control)
        {
            if (!string.IsNullOrEmpty(control.Name))
            {
                return control.Name;
            }
            if (!string.IsNullOrEmpty(control.Text))
            {
                return control.Text;
            }
            return control.GetType().Name;
        }

        private void ShowDiagnosticsResult(List<string> issues)
        {
            Form dialog = new Form();
            Theme.Apply(dialog);
            dialog.Text = "تشخيص التخطيط (DEBUG)";
            dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
            dialog.MinimizeBox = false;
            dialog.MaximizeBox = false;
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.Size = new Size(720, 480);
            Theme.ApplyMinimumSize(dialog);

            TextBox output = new TextBox();
            output.Multiline = true;
            output.ReadOnly = true;
            output.ScrollBars = ScrollBars.Vertical;
            output.SetBounds(14, 14, 676, 380);
            output.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            output.Font = Theme.GridFont();
            output.Text = issues.Count == 0
                ? "لا مشكلات مكتشفة في الفحص المحافظ (خارج الحدود/حجم صفري)."
                : string.Join("\r\n", issues.ToArray());
            dialog.Controls.Add(output);

            Button close = new Button();
            close.Text = "إغلاق";
            close.SetBounds(535, 406, 155, 34);
            close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            close.Click += delegate { dialog.Close(); };
            Theme.StylePrimaryButton(close);
            dialog.Controls.Add(close);

            dialog.ShowDialog(this);
        }

        // --------------------------------------------------------------
        // Tab 2: component gallery (live Theme/UiComponents/ListScreens APIs)
        // --------------------------------------------------------------

        private void BuildComponentsTab(TabPage page)
        {
            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.AutoScroll = true;
            flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false;
            flow.BackColor = Theme.PageBackColor;
            flow.Padding = new Padding(12);

            flow.Controls.Add(Section("الأزرار الأربعة + زر الأيقونة (Theme.Style*Button)",
                MakeButton("حفظ", Theme.StylePrimaryButton),
                MakeButton("إلغاء", Theme.StyleSecondaryButton),
                MakeButton("حذف", Theme.StyleDangerButton),
                MakeButton("اعتماد", Theme.StyleSuccessButton),
                MakeIconButton()));

            TextBox multiline = new TextBox();
            Theme.StyleMultilineInput(multiline);
            multiline.SetBounds(0, 0, 240, 60);

            TextBox search = UiComponents.CreateSearchBox(delegate { });

            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Items.Add("خيار تجريبي");
            combo.SelectedIndex = 0;
            combo.SetBounds(0, 0, 160, 26);
            Theme.StyleInput(combo);

            CheckBox checkbox = new CheckBox();
            checkbox.Text = "خيار تجريبي";
            checkbox.SetBounds(0, 0, 140, 24);
            Theme.StyleInput(checkbox);

            flow.Controls.Add(Section("الإدخال: نصي / بحث (CreateSearchBox) / متعدد الأسطر / قائمة / خيار",
                MakeTextBox(), search, multiline, combo, checkbox));

            flow.Controls.Add(Section("بطاقات الإحصاء (BuildSummaryCard ×4 النغمات)",
                Theme.BuildSummaryCard("موظفون", "128", "Primary"),
                Theme.BuildSummaryCard("حاضر اليوم", "121", "Ok"),
                Theme.BuildSummaryCard("إجازات", "9", "Warn"),
                Theme.BuildSummaryCard("متأخرون", "4", "Bad")));

            flow.Controls.Add(Section("شبكة بيانات (StyleGrid + StyleStatusColumn)",
                BuildGalleryGrid()));

            flow.Controls.Add(Section("تسميات القوائم (ListScreens)",
                MakeCountLabel(), MakeEmptyLabel()));

            page.Controls.Add(flow);
        }

        private delegate void ButtonStyler(Button button);

        private Button MakeButton(string text, ButtonStyler styler)
        {
            Button button = new Button();
            button.Text = text;
            button.SetBounds(0, 0, 96, 34);
            styler(button);
            return button;
        }

        private Button MakeIconButton()
        {
            Button button = new Button();
            button.Text = "≡";
            Theme.StyleIconButton(button);
            return button;
        }

        private TextBox MakeTextBox()
        {
            TextBox box = new TextBox();
            box.SetBounds(0, 0, 200, 26);
            Theme.StyleInput(box);
            return box;
        }

        private Label MakeCountLabel()
        {
            Label label = ListScreens.CreateCountLabel();
            ListScreens.UpdateCount(label, 42);
            return label;
        }

        private Label MakeEmptyLabel()
        {
            Label label = ListScreens.CreateEmptyLabel("لا توجد بيانات لعرضها");
            label.Width = 180;
            return label;
        }

        private DataGridView BuildGalleryGrid()
        {
            DataGridView grid = new DataGridView();
            grid.SetBounds(0, 0, 716, 170);
            Theme.StyleGrid(grid);
            grid.Columns.Add("ColName", "الاسم");
            grid.Columns.Add("ColDept", "القسم");
            grid.Columns.Add("Status", "الحالة");
            grid.Columns[0].FillWeight = 40;
            grid.Columns[1].FillWeight = 30;
            grid.Columns[2].FillWeight = 30;
            grid.Rows.Add("أحمد محمد", "الموارد البشرية", "معتمد");
            grid.Rows.Add("سارة علي", "المالية", "معلق");
            grid.Rows.Add("خالد حسن", "العمليات", "مرفوض");
            grid.Rows.Add("منى إبراهيم", "الموارد البشرية", "معتمد");
            Theme.StyleStatusColumn(grid, "Status");
            return grid;
        }

        /// <summary>One gallery section: a Theme-styled card with a small
        /// caption and its sample controls laid horizontally.</summary>
        private Panel Section(string title, params Control[] items)
        {
            Panel card = new Panel();
            card.Width = 748;
            Theme.StyleCard(card);

            Label caption = new Label();
            caption.Text = title;
            caption.SetBounds(16, 10, 716, 22);
            caption.TextAlign = ContentAlignment.MiddleRight;
            caption.ForeColor = Theme.MutedTextColor;
            caption.Font = Theme.SmallFont();
            card.Controls.Add(caption);

            int x = 16;
            int tallest = 0;
            foreach (Control item in items)
            {
                item.Location = new Point(x, 40);
                card.Controls.Add(item);
                x += item.Width + 12;
                if (item.Height > tallest)
                {
                    tallest = item.Height;
                }
            }
            card.Height = 40 + tallest + 14;
            return card;
        }

        // --------------------------------------------------------------

        private void CloseAllPreviews()
        {
            for (int i = _openPreviews.Count - 1; i >= 0; i--)
            {
                Form preview = _openPreviews[i];
                if (!preview.IsDisposed)
                {
                    preview.Close();
                }
            }
            _openPreviews.Clear();
        }

        private void OnHostClosing(object sender, FormClosingEventArgs args)
        {
            CloseAllPreviews();
        }
    }
}
#endif
