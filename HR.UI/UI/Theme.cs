using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HR.UI.UI
{
    /// <summary>
    /// Shared UI theme (rule 25): Arabic RTL, Cairo font with graceful fallback,
    /// calm colors, standardized dialogs.
    /// </summary>
    public static class Theme
    {
        public const string AppTitle = "Modern Time — إدارة الموارد البشرية والحضور";

        public static Color HeaderColor { get { return Color.FromArgb(43, 87, 154); } }
        public static Color HeaderTextColor { get { return Color.White; } }
        /// <summary>Dark body text for labels on the form default (light grey) background -
        /// white HeaderTextColor is only for text sitting on HeaderColor surfaces.</summary>
        public static Color BodyTextColor { get { return Color.FromArgb(45, 55, 70); } }
        public static Color RowAlternateColor { get { return Color.FromArgb(240, 245, 250); } }
        public static Color ToolbarColor { get { return Color.FromArgb(238, 242, 247); } }
        public static Color StatusOk { get { return Color.FromArgb(46, 128, 89); } }
        public static Color StatusWarn { get { return Color.FromArgb(196, 133, 29); } }
        public static Color StatusBad { get { return Color.FromArgb(178, 55, 55); } }

        // ---- Design-system primitives (item 6.2): the single source every
        // ---- screen must style from. Additive layer over the legacy API;
        // ---- existing call sites keep their exact behavior.

        /// <summary>Typography scale. The Cairo/Segoe fallback lives only in
        /// Font(float); screens pick a named size from this scale.</summary>
        public const float SizePageTitle = 12f;
        public const float SizeSectionTitle = 11f;
        public const float SizeBody = 9.75f;
        public const float SizeGrid = 9.5f;
        public const float SizeSmall = 9f;

        /// <summary>Spacing scale (pixels) and the fixed chrome heights.</summary>
        public const int SpaceSmall = 8;
        public const int SpaceMedium = 12;
        public const int SpaceLarge = 16;
        public const int HeaderHeight = 44;
        public const int DialogButtonHeight = 34;
        public const int DialogButtonWidth = 150;

        /// <summary>Surfaces and lines: white cards on the light page background,
        /// a calm border, and the muted grey used for hints and empty states.</summary>
        public static Color SurfaceColor { get { return Color.White; } }
        public static Color PageBackColor { get { return Color.FromArgb(246, 248, 251); } }
        public static Color BorderColor { get { return Color.FromArgb(222, 228, 236); } }
        public static Color MutedTextColor { get { return Color.FromArgb(140, 150, 165); } }
        /// <summary>Informational accent (the brand blue) for info pills and links.</summary>
        public static Color StatusInfo { get { return HeaderColor; } }

        // ---- Derived palette tokens (UI phase 02): every literal Color.FromArgb
        // ---- that used to live in a screen now resolves here. Values are
        // ---- byte-identical to the literals they replaced; Dark Theme is
        // ---- deferred by owner decision - these stay static tokens so a
        // ---- future palette layer can swap them without touching screens.

        /// <summary>Muted text sitting on HeaderColor surfaces (splash subtitle, about).</summary>
        public static Color HeaderTextMuted { get { return Color.FromArgb(214, 226, 244); } }
        /// <summary>Secondary text on HeaderColor surfaces (splash backup/license lines).</summary>
        public static Color HeaderTextSubtle { get { return Color.FromArgb(178, 198, 226); } }
        /// <summary>Darker header band (splash version strip).</summary>
        public static Color HeaderBandDark { get { return Color.FromArgb(33, 68, 122); } }

        /// <summary>Bad-state row highlight background.</summary>
        public static Color RowBadBackground { get { return Color.FromArgb(250, 235, 235); } }
        /// <summary>Warn-state row highlight background.</summary>
        public static Color RowWarnBackground { get { return Color.FromArgb(253, 246, 230); } }

        /// <summary>Dark figure text (chart values, db-size caption).</summary>
        public static Color ChartTextColor { get { return Color.FromArgb(60, 72, 90); } }
        /// <summary>Chart axis hint text.</summary>
        public static Color ChartAxisLabelColor { get { return Color.FromArgb(150, 158, 170); } }
        /// <summary>Chart label / print footer text.</summary>
        public static Color ChartLabelText { get { return Color.FromArgb(110, 120, 135); } }
        /// <summary>Chart axes and print grid rules.</summary>
        public static Color RuleLineColor { get { return Color.FromArgb(210, 218, 228); } }
        public static Color ChartBarOk { get { return Color.FromArgb(43, 140, 100); } }
        public static Color ChartBarBad { get { return Color.FromArgb(178, 60, 60); } }
        public static Color ChartBarInfo { get { return Color.FromArgb(90, 120, 170); } }

        /// <summary>Demo-data status text.</summary>
        public static Color StatusDemoText { get { return Color.FromArgb(150, 90, 30); } }
        /// <summary>Employee photo placeholder surface.</summary>
        public static Color PhotoPlaceholderBack { get { return Color.FromArgb(244, 246, 250); } }
        /// <summary>Locked / late emphasis text.</summary>
        public static Color StateLockedText { get { return Color.FromArgb(160, 60, 20); } }
        /// <summary>Unlocked / on-time emphasis text.</summary>
        public static Color StateUnlockedText { get { return Color.FromArgb(20, 110, 60); } }
        /// <summary>License value text (about/license screens).</summary>
        public static Color LicenseValueText { get { return Color.FromArgb(40, 52, 70); } }
        /// <summary>Unselected navigation outline.</summary>
        public static Color NavOutlineColor { get { return Color.FromArgb(120, 120, 120); } }
        /// <summary>Unselected navigation text.</summary>
        public static Color NavIdleText { get { return Color.FromArgb(55, 65, 80); } }
        /// <summary>Print footer box text.</summary>
        public static Color PrintBoxText { get { return Color.FromArgb(60, 70, 85); } }
        /// <summary>Print sub-header (report title) text.</summary>
        public static Color PrintSubHeaderText { get { return Color.FromArgb(90, 100, 115); } }

        public static Font TitleFont() { return Font(SizePageTitle); }
        public static Font SectionFont() { return Font(SizeSectionTitle); }
        public static Font BodyFont() { return Font(SizeBody); }
        public static Font GridFont() { return Font(SizeGrid); }
        public static Font SmallFont() { return Font(SizeSmall); }

        /// <summary>Primary action (exactly one per form): brand blue, white
        /// text, dialog height.</summary>
        public static void StylePrimaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = HeaderColor;
            button.ForeColor = HeaderTextColor;
            button.FlatAppearance.BorderColor = HeaderColor;
            button.Height = DialogButtonHeight;
            button.UseVisualStyleBackColor = false;
        }

        /// <summary>Secondary action: light surface, calm border, dark text.</summary>
        public static void StyleSecondaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = SurfaceColor;
            button.ForeColor = BodyTextColor;
            button.FlatAppearance.BorderColor = BorderColor;
            button.Height = DialogButtonHeight;
            button.UseVisualStyleBackColor = false;
        }

        /// <summary>Dangerous action (delete/restore/overwrite): red, kept
        /// visually separate from the daily actions.</summary>
        public static void StyleDangerButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = StatusBad;
            button.ForeColor = HeaderTextColor;
            button.FlatAppearance.BorderColor = StatusBad;
            button.Height = DialogButtonHeight;
            button.UseVisualStyleBackColor = false;
        }

        /// <summary>Positive action (approve/confirm/save-final): the StatusOk
        /// green with the same shape as the other action buttons. Part of the
        /// phase-04 component API; adopted per screen during phases 07/08.</summary>
        public static void StyleSuccessButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = StatusOk;
            button.ForeColor = HeaderTextColor;
            button.FlatAppearance.BorderColor = StatusOk;
            button.Height = DialogButtonHeight;
            button.UseVisualStyleBackColor = false;
        }

        /// <summary>Compact square button (28x28) for a single glyph icon
        /// (see MenuIcons glyphs). Secondary-styled: light surface, calm border.
        /// The caller sets the glyph text; the component keeps the small
        /// footprint so toolbars stay dense.</summary>
        public static void StyleIconButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = SurfaceColor;
            button.ForeColor = BodyTextColor;
            button.FlatAppearance.BorderColor = BorderColor;
            button.Size = new Size(28, 28);
            button.UseVisualStyleBackColor = false;
        }

        /// <summary>White card surface with a one-pixel calm border — the
        /// container for dashboard summary cards and grouped sections.</summary>
        public static void StyleCard(Panel card)
        {
            card.BackColor = SurfaceColor;
            card.BorderStyle = BorderStyle.None;
            card.Paint += delegate(object sender, PaintEventArgs args)
            {
                Panel panel = sender as Panel;
                if (panel == null || panel.Width < 1 || panel.Height < 1)
                {
                    return;
                }
                using (Pen border = new Pen(BorderColor))
                {
                    Rectangle edge = panel.ClientRectangle;
                    edge.Width -= 1;
                    edge.Height -= 1;
                    args.Graphics.DrawRectangle(border, edge);
                }
            };
        }

        /// <summary>Summary card per UI_DESIGN_SPEC: 120x74 white surface, calm
        /// border, top tone strip (Ok/Warn/Bad/Primary). Spec-shaped wrapper;
        /// callers that need to update the value later use the out overload.</summary>
        public static Panel BuildSummaryCard(string title, string value, string tone)
        {
            Label valueLabel;
            return BuildSummaryCard(title, value, tone, out valueLabel);
        }

        public static Panel BuildSummaryCard(string title, string value, string tone, out Label valueLabel)
        {
            Color toneColor = StatusOk;
            if (string.Equals(tone, "Warn", StringComparison.Ordinal))
            {
                toneColor = StatusWarn;
            }
            else if (string.Equals(tone, "Bad", StringComparison.Ordinal))
            {
                toneColor = StatusBad;
            }
            else if (string.Equals(tone, "Primary", StringComparison.Ordinal))
            {
                toneColor = HeaderColor;
            }

            Panel card = new Panel();
            card.Size = new Size(120, 74);
            StyleCard(card);

            Label strip = new Label();
            strip.Dock = DockStyle.Top;
            strip.Height = 4;
            strip.BackColor = toneColor;

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = 24;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            lblTitle.ForeColor = MutedTextColor;
            lblTitle.Font = SmallFont();

            valueLabel = new Label();
            valueLabel.Text = string.IsNullOrEmpty(value) ? "—" : value;
            valueLabel.Dock = DockStyle.Fill;
            valueLabel.TextAlign = ContentAlignment.MiddleCenter;
            valueLabel.ForeColor = BodyTextColor;
            valueLabel.Font = Font(10.5f);

            // Reverse z-order docking (FrmEmployeeFile header lesson): the strip
            // added last claims the top edge first, then the title, then the
            // value label fills what remains.
            card.Controls.Add(valueLabel);
            card.Controls.Add(lblTitle);
            card.Controls.Add(strip);
            return card;
        }

        /// <summary>Workspace tab control: Arabic RTL with the grid text size.</summary>
        public static void StyleTabs(TabControl tabs)
        {
            tabs.RightToLeft = RightToLeft.Yes;
            tabs.Font = GridFont();
            tabs.SizeMode = TabSizeMode.Normal;
            tabs.DrawMode = TabDrawMode.Normal;
        }

        /// <summary>Right-aligned Arabic field label above its input.</summary>
        public static void StyleFieldLabel(Label label)
        {
            label.Font = SmallFont();
            label.ForeColor = BodyTextColor;
            label.TextAlign = ContentAlignment.TopRight;
        }

        /// <summary>Single-line input styling shared by TextBox/ComboBox fields.</summary>
        public static void StyleInput(Control input)
        {
            input.Font = BodyFont();
            input.ForeColor = BodyTextColor;
        }

        /// <summary>Search field styling: body input look at the toolbar width
        /// used by list screens (FrmEmployees pattern). Composite search
        /// behaviour (debounce + Enter) lives in UiComponents.CreateSearchBox.</summary>
        public static void StyleSearchInput(TextBox input)
        {
            StyleInput(input);
            input.Width = 160;
        }

        /// <summary>Multiline input styling: body input look plus the multiline
        /// switches. The caller sets Height (multiline boxes are content-sized).</summary>
        public static void StyleMultilineInput(TextBox input)
        {
            StyleInput(input);
            input.Multiline = true;
            input.ScrollBars = ScrollBars.Vertical;
            input.AcceptsReturn = true;
        }

        private static Icon _appIcon;

        /// <summary>
        /// Application icon (embedded in ModernTime.exe via ApplicationIcon).
        /// Extracted lazily once; never throws — a null result simply leaves the
        /// form with the default system icon.
        /// </summary>
        public static Icon AppIcon
        {
            get
            {
                if (_appIcon == null)
                {
                    try
                    {
                        _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    }
                    catch (Exception)
                    {
                        _appIcon = null;
                    }
                }
                return _appIcon;
            }
        }

        /// <summary>Cairo font when installed, otherwise Segoe UI of the same size.</summary>
        public static Font Font(float size)
        {
            try
            {
                foreach (FontFamily family in FontFamily.Families)
                {
                    if (string.Equals(family.Name, "Cairo", StringComparison.OrdinalIgnoreCase))
                    {
                        return new Font(family, size, FontStyle.Regular);
                    }
                }
            }
            catch (Exception)
            {
                // Font enumeration failure is non-fatal; fall through to Segoe UI.
            }
            return new Font("Segoe UI", size, FontStyle.Regular);
        }

        /// <summary>Bold weight of the same family/scale (phase 02: the two
        /// former inline new Font deviations resolve here).</summary>
        public static Font FontBold(float size)
        {
            return new Font(Font(size), FontStyle.Bold);
        }

        // ------------------------------------------------------------------
        // Layout engine (UI phase 03). Small helpers that give every form a
        // predictable minimum footprint and per-monitor DPI behaviour without
        // touching business logic. See Docs/UI/LAYOUT_ENGINE.md.
        // ------------------------------------------------------------------

        /// <summary>System DPI scale (96 DPI = 1.0), read once from the screen
        /// device context and cached. Under the app.manifest System-aware
        /// setting every monitor reports the primary system DPI, so one value
        /// is valid for the whole session. Falls back to 1.0 if GDI+ reports
        /// nothing usable.</summary>
        private static float dpiScale = -1f;
        public static float DpiScale
        {
            get
            {
                if (dpiScale < 0f)
                {
                    dpiScale = 1f;
                    try
                    {
                        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                        {
                            if (g.DpiX > 0f)
                            {
                                dpiScale = g.DpiX / 96f;
                            }
                        }
                    }
                    catch
                    {
                        dpiScale = 1f;
                    }
                }
                return dpiScale;
            }
        }

        /// <summary>Scales a design-time pixel measurement by the system DPI.
        /// Use for new layout code that must keep its physical size across
        /// 96/120/144 DPI machines.</summary>
        public static int Scale(int px)
        {
            return (int)Math.Round(px * DpiScale);
        }

        /// <summary>Locks the form's CURRENT size as its minimum: the layout is
        /// built for the design size set right before this call, so shrinking
        /// below it would truncate controls. MUST be called AFTER the form's
        /// ClientSize/Size is set (Theme.Apply runs before sizing, so it cannot
        /// capture the right value). A screen that legitimately needs to shrink
        /// below its design size must clear MinimumSize explicitly — that is a
        /// documented, deliberate decision, not the default.</summary>
        public static void ApplyMinimumSize(Form form)
        {
            form.MinimumSize = form.Size;
        }

        /// <summary>Turns on container-level overflow scrolling for a form whose
        /// content may exceed the available client area. Opt-in per screen (not
        /// applied in bulk): each screen must be visually checked with scroll
        /// bars enabled. AutoScaleMode is deliberately NOT set anywhere — the
        /// code-built forms have no AutoScaleDimensions base, so enabling it
        /// would either do nothing or divide by zero (see LAYOUT_ENGINE.md).</summary>
        public static void EnableOverflowScroll(Form form)
        {
            form.AutoScroll = true;
        }

        /// <summary>Applies RTL + Arabic font to a TOP-LEVEL dialog form, where Windows
        /// full-layout mirroring (RightToLeftLayout) works correctly.</summary>
        public static void Apply(Form form)
        {
            Apply(form, true);
        }

        /// <summary>mirrored=false is required for the MDI shell and MDI children:
        /// Windows does not apply mirrored layout (WS_EX_LAYOUTRTL) to MDI parent or
        /// child windows, and owner-drawn chrome is undefined under mirroring. Those
        /// screens get right-to-left flow from their containers instead (see the
        /// FlowLayoutPanel note: RTL=Yes already reverses FlowLayoutPanel flow).</summary>
        public static void Apply(Form form, bool mirrored)
        {
            form.RightToLeft = RightToLeft.Yes;
            form.RightToLeftLayout = mirrored;
            form.Font = BodyFont();
            form.Icon = null;
        }

        public static void StyleHeader(Panel header)
        {
            header.BackColor = HeaderColor;
            header.Height = HeaderHeight;
        }

        public static void StyleGrid(DataGridView grid)
        {
            grid.RightToLeft = RightToLeft.Yes;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = HeaderColor;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = HeaderTextColor;
            grid.ColumnHeadersDefaultCellStyle.Font = GridFont();
            grid.ColumnHeadersHeight = 32;
            grid.DefaultCellStyle.Font = GridFont();
            grid.RowTemplate.Height = 26;
            grid.AlternatingRowsDefaultCellStyle.BackColor = RowAlternateColor;
            grid.Paint += GridEmptyStatePaint; // unified Arabic empty state for every themed grid
        }

        /// <summary>Draws a centered Arabic hint when a themed grid has no rows yet.</summary>
        private static void GridEmptyStatePaint(object sender, PaintEventArgs args)
        {
            DataGridView grid = sender as DataGridView;
            if (grid == null || grid.RowCount > 0 || grid.Columns.Count == 0 || grid.IsDisposed)
            {
                return;
            }
            Rectangle area = grid.ClientRectangle;
            area.Y += grid.ColumnHeadersHeight;
            area.Height -= grid.ColumnHeadersHeight;
            if (area.Height <= 0)
            {
                return;
            }
            args.Graphics.FillRectangle(Brushes.White, area);
            StringFormat format = new StringFormat();
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;
            format.FormatFlags = StringFormatFlags.DirectionRightToLeft;
            using (SolidBrush brush = new SolidBrush(MutedTextColor))
            {
                args.Graphics.DrawString("لا توجد بيانات لعرضها", SectionFont(), brush, area, format);
            }
        }

        /// <summary>
        /// Status color pill: colors the cells of a translated-Arabic status column
        /// (معلق = warning, معتمد = ok, مرفوض = bad). Call once after building columns.
        /// </summary>
        public static void StyleStatusColumn(DataGridView grid, string columnName)
        {
            grid.CellFormatting += delegate(object sender, DataGridViewCellFormattingEventArgs args)
            {
                if (args.RowIndex < 0)
                {
                    return;
                }
                DataGridView view = sender as DataGridView;
                if (view == null || view.Columns[args.ColumnIndex].Name != columnName)
                {
                    return;
                }
                string value = args.Value != null ? args.Value.ToString() : null;
                Color? pill = StatusPillColor(value);
                if (pill.HasValue)
                {
                    args.CellStyle.BackColor = pill.Value;
                    args.CellStyle.ForeColor = Color.White;
                    args.CellStyle.SelectionBackColor = pill.Value;
                    args.CellStyle.SelectionForeColor = Color.White;
                }
            };
        }

        /// <summary>Maps a translated Arabic status word to its pill color; null = no pill.</summary>
        public static Color? StatusPillColor(string status)
        {
            if (string.IsNullOrEmpty(status))
            {
                return null;
            }
            if (status == "معتمد" || status == "نشط" || status == "مطبق")
            {
                return StatusOk;
            }
            if (status == "معلق" || status == "بانتظار الاعتماد" || status == "قيد الانتظار")
            {
                return StatusWarn;
            }
            if (status == "مرفوض" || status == "مؤرشف" || status == "ملغي")
            {
                return StatusBad;
            }
            return null;
        }

        public static void ShowError(string message)
        {
            MessageBox.Show(null, message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error,
                MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        public static void ShowInfo(string message)
        {
            MessageBox.Show(null, message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information,
                MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        /// <summary>Warning dialog in the same RTL shape as ShowError/ShowInfo —
        /// for non-fatal cautions that still need the user's attention.</summary>
        public static void ShowWarn(string message)
        {
            MessageBox.Show(null, message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        /// <summary>
        /// Runs a long operation with a wait cursor on the owner form and
        /// disables the triggering control: the UI does not look frozen and a
        /// second click cannot re-enter the operation. Use for every
        /// database/file-heavy handler.
        /// </summary>
        public static void RunBusy(Control gate, Action work)
        {
            Form owner = gate == null ? null : gate.FindForm();
            bool gateWasEnabled = gate != null && gate.Enabled;
            if (owner != null)
            {
                owner.UseWaitCursor = true;
            }
            if (gate != null)
            {
                gate.Enabled = false;
            }
            try
            {
                work();
            }
            finally
            {
                if (owner != null)
                {
                    owner.UseWaitCursor = false;
                }
                if (gate != null)
                {
                    gate.Enabled = gateWasEnabled;
                }
            }
        }

        public static bool Confirm(string message)
        {
            DialogResult result = MessageBox.Show(null, message, AppTitle, MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            return result == DialogResult.Yes;
        }

        /// <summary>
        /// Binds a Key/Value dictionary to a combo. An empty dictionary is left
        /// unbound: WinForms cannot resolve display/value member names on an
        /// empty dictionary and throws "Cannot bind to the new display member".
        /// </summary>
        public static void BindDictionary(ComboBox combo, Dictionary<int, string> options)
        {
            if (options == null || options.Count == 0)
            {
                combo.DataSource = null;
                combo.SelectedIndex = -1;
                return;
            }
            combo.DataSource = new BindingSource(options, null);
            combo.DisplayMember = "Value";
            combo.ValueMember = "Key";
        }
    }
}
