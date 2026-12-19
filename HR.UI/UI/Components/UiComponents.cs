using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HR.UI.UI
{
    /// <summary>
    /// Reusable UI components (UI phase 04). Additive library built strictly on
    /// Theme + ListScreens tokens: no screen adopts it yet — adoption happens
    /// per screen during phases 07/08 with visual checks. See Docs/UI/COMPONENTS.md.
    /// C# 5 only.
    /// </summary>
    public static class UiComponents
    {
        /// <summary>
        /// Creates a debounced search box in the unified look
        /// (Theme.StyleSearchInput + Arabic cue banner). Fires <paramref name="onSearch"/>
        /// 350ms after typing stops, immediately on Enter, and once on creation
        /// is never fired (caller drives the initial load as today).
        /// The timer is disposed with the box, so it can be dropped into any form.
        /// </summary>
        public static TextBox CreateSearchBox(Action onSearch)
        {
            TextBox box = new TextBox();
            Theme.StyleSearchInput(box);
            SetPlaceholder(box, "\u0628\u062d\u062b...");

            System.Windows.Forms.Timer debounce = new System.Windows.Forms.Timer();
            debounce.Interval = 350;
            debounce.Tick += delegate
            {
                debounce.Stop();
                if (onSearch != null)
                {
                    onSearch();
                }
            };
            box.Disposed += delegate { debounce.Dispose(); };

            box.TextChanged += delegate
            {
                debounce.Stop();
                debounce.Start();
            };
            box.KeyDown += delegate(object sender, KeyEventArgs args)
            {
                if (args.KeyCode == Keys.Enter)
                {
                    args.SuppressKeyPress = true;
                    debounce.Stop();
                    if (onSearch != null)
                    {
                        onSearch();
                    }
                }
            };
            return box;
        }

        /// <summary>
        /// Client-side grid filter (searchable-grid pattern): hides rows whose
        /// formatted cell text does not contain the box text (case-insensitive,
        /// ordinal). Server-searched screens (FrmEmployees style) should keep
        /// their BLL filters; use this only for already-loaded grids.
        /// The currency row may refuse Visible=false while bound — such rows
        /// stay visible (fail-open, never throws).
        /// </summary>
        public static void AttachGridFilter(DataGridView grid, TextBox source)
        {
            if (grid == null || source == null)
            {
                return;
            }
            source.TextChanged += delegate
            {
                FilterGrid(grid, source.Text);
            };
        }

        /// <summary>Applies the filter text to the grid immediately.</summary>
        public static void FilterGrid(DataGridView grid, string text)
        {
            if (grid == null || grid.Columns.Count == 0)
            {
                return;
            }
            string needle = (text == null ? "" : text).Trim();
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }
                if (needle.Length == 0)
                {
                    row.Visible = true;
                    continue;
                }
                bool match = false;
                foreach (DataGridViewCell cell in row.Cells)
                {
                    object value = cell.FormattedValue;
                    if (value != null && value.ToString().IndexOf(needle,
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        match = true;
                        break;
                    }
                }
                try
                {
                    row.Visible = match;
                }
                catch
                {
                    // Bound currency row (or shared row) cannot hide — fail open.
                }
            }
        }

        /// <summary>
        /// Arabic cue banner (watermark) for an empty TextBox via
        /// EM_SETCUEBANNER. Cosmetic only: banner may not render while the
        /// control is focused or under mirrored RTL layout — absence is safe.
        /// </summary>
        public static void SetPlaceholder(TextBox box, string placeholder)
        {
            if (box == null || box.IsHandleCreated == false)
            {
                // Defer until the handle exists: the message needs an HWND.
                box.HandleCreated += delegate { SetPlaceholder(box, placeholder); };
                return;
            }
            SendMessage(box.Handle, 0x1501, (IntPtr)1, placeholder);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
    }
}
