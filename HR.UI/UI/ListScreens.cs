using System;
using System.Drawing;
using System.Windows.Forms;

namespace HR.UI.UI
{
    /// <summary>
    /// Shared building blocks for list screens (phase-2 item 6.5): the result
    /// counter label and the standard empty-state overlay. Pure UI assembly —
    /// each screen keeps owning its data load, permissions and action handlers;
    /// this helper only standardizes how the count and the "no data" state are
    /// presented (same pattern as FrmApprovals / FrmDashboard).
    /// </summary>
    public static class ListScreens
    {
        /// <summary>Muted counter label appended to the toolbar (e.g. "12 سجل").</summary>
        public static Label CreateCountLabel()
        {
            Label label = new Label();
            label.AutoSize = true;
            label.Margin = new Padding(8, 14, 8, 0);
            label.ForeColor = Theme.MutedTextColor;
            label.Font = Theme.SmallFont();
            return label;
        }

        /// <summary>Refreshes the counter text from the bound grid row count.</summary>
        public static void UpdateCount(Label label, int rowCount)
        {
            label.Text = rowCount.ToString() + " سجل";
        }

        /// <summary>Fill-docked empty-state label; hidden until UpdateEmpty turns it on.</summary>
        public static Label CreateEmptyLabel(string message)
        {
            Label label = new Label();
            label.Text = message;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.ForeColor = Theme.MutedTextColor;
            label.Font = Theme.Font(11f);
            label.Visible = false;
            return label;
        }

        /// <summary>
        /// Applies the empty state after binding: the overlay shows and the grid
        /// hides when there are no rows, and vice versa (mutually exclusive
        /// Visible toggles, as in FrmApprovals and FrmDashboard).
        /// </summary>
        public static void UpdateEmpty(Label label, DataGridView grid, int rowCount)
        {
            bool empty = rowCount == 0;
            label.Visible = empty;
            grid.Visible = !empty;
        }
    }
}
