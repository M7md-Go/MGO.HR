using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// Module landing page (IA section 4, phase 3, U1 pattern): a read-only
    /// per-unit home gathering the unit's task links and its own alert
    /// counters. Task links are derived by walking the SAME permission-gated
    /// menu tree the shell built (single source of truth — link visibility
    /// equals the menu exactly); alerts come read-only from the guarded
    /// AlertsBLL.Summary() whose sources are permission-checked at their own
    /// BLL. No demo data and no dead buttons: every link maps to an existing
    /// OpenModule id.
    /// </summary>
    public class FrmModuleHome : Form
    {
        private readonly FrmMain _main;
        private readonly ToolStripMenuItem _sourceMenu;
        private readonly List<string> _moduleIds = new List<string>();
        private FlowLayoutPanel _pnlTasks;
        private FlowLayoutPanel _pnlAlerts;
        private Label _lblAlertsState;

        public FrmModuleHome(FrmMain main, ToolStripMenuItem sourceMenu)
        {
            _main = main;
            _sourceMenu = sourceMenu;
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied — RTL flow comes from the containers
            Text = sourceMenu.Text + " — نظرة عامة";
            ClientSize = new Size(1150, 620);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = sourceMenu.Text + " — صفحة الوحدة (المهام والتنبيهات)";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel container = new FlowLayoutPanel();
            container.Dock = DockStyle.Fill;
            container.FlowDirection = FlowDirection.TopDown;
            container.WrapContents = false;
            container.AutoScroll = true;
            container.Padding = new Padding(12, 10, 12, 10);

            Label lblTasks = new Label();
            lblTasks.Text = "مهام الوحدة:";
            lblTasks.AutoSize = true;
            lblTasks.Font = Theme.Font(10.5f);
            lblTasks.ForeColor = Theme.BodyTextColor;
            lblTasks.Margin = new Padding(3, 6, 3, 2);

            _pnlTasks = new FlowLayoutPanel();
            // FlowLayoutPanel: RTL=Yes (inherited from the form) already reverses the flow;
            // an explicit RightToLeft cancelled that reversal and rendered the bar left-to-right.
            _pnlTasks.FlowDirection = FlowDirection.LeftToRight;
            _pnlTasks.WrapContents = true;
            _pnlTasks.AutoSize = true;
            _pnlTasks.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _pnlTasks.Margin = new Padding(3, 2, 3, 10);

            Label lblAlerts = new Label();
            lblAlerts.Text = "تنبيهات هذه الوحدة:";
            lblAlerts.AutoSize = true;
            lblAlerts.Font = Theme.Font(10.5f);
            lblAlerts.ForeColor = Theme.BodyTextColor;
            lblAlerts.Margin = new Padding(3, 6, 3, 2);

            _pnlAlerts = new FlowLayoutPanel();
            _pnlAlerts.FlowDirection = FlowDirection.TopDown;
            _pnlAlerts.WrapContents = false;
            _pnlAlerts.AutoSize = true;
            _pnlAlerts.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _pnlAlerts.Margin = new Padding(3, 2, 3, 4);

            _lblAlertsState = new Label();
            _lblAlertsState.Text = "";
            _lblAlertsState.AutoSize = true;
            _lblAlertsState.ForeColor = Theme.BodyTextColor;
            _lblAlertsState.Margin = new Padding(3, 2, 3, 6);

            container.Controls.Add(lblTasks);
            container.Controls.Add(_pnlTasks);
            container.Controls.Add(lblAlerts);
            container.Controls.Add(_pnlAlerts);
            container.Controls.Add(_lblAlertsState);

            Controls.Add(container);
            Controls.Add(header);

            BuildTaskLinks();
            LoadAlerts();
        }

        /// <summary>Collects this unit's task links through the shell's own
        /// menu walk — the permission state matches the menu exactly.</summary>
        private void BuildTaskLinks()
        {
            List<KeyValuePair<string, string>> links = new List<KeyValuePair<string, string>>();
            try
            {
                _main.CollectNavLinks(_sourceMenu.DropDownItems, links);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmModuleHome.BuildTaskLinks");
            }
            foreach (KeyValuePair<string, string> link in links)
            {
                _moduleIds.Add(link.Key);
                // approved 7-d (option 1): task links render as secondary
                // Theme buttons instead of LinkLabels; the walk through
                // CollectNavLinks and the OpenModule targets are unchanged.
                Button item = new Button();
                item.Text = link.Value;
                item.AutoSize = true;
                Theme.StyleSecondaryButton(item);
                item.Margin = new Padding(3, 6, 3, 6);
                string target = link.Key;
                item.Click += delegate { _main.OpenModule(target); };
                _pnlTasks.Controls.Add(item);
            }
            if (links.Count == 0)
            {
                Label empty = new Label();
                empty.Text = "لا توجد مهام متاحة لك في هذه الوحدة.";
                empty.AutoSize = true;
                empty.ForeColor = Theme.BodyTextColor;
                _pnlTasks.Controls.Add(empty);
            }
        }

        /// <summary>Shows this unit's alerts (read-only over the guarded
        /// Summary); an alert belongs here when its ModuleId is one of the
        /// unit's own menu ids. Failing sources are skipped by the BLL.</summary>
        private void LoadAlerts()
        {
            try
            {
                AlertSummary summary = AlertsBLL.Summary();
                int shown = 0;
                if (summary != null && summary.Items != null)
                {
                    foreach (AlertItem alert in summary.Items)
                    {
                        if (alert == null || string.IsNullOrEmpty(alert.ModuleId) ||
                            _moduleIds.IndexOf(alert.ModuleId) < 0)
                        {
                            continue;
                        }
                        LinkLabel item = new LinkLabel();
                        item.Text = alert.Category + ": " + alert.Message;
                        item.AutoSize = true;
                        item.MaximumSize = new Size(1000, 0);
                        item.LinkBehavior = LinkBehavior.HoverUnderline;
                        item.LinkColor = string.Equals(alert.Severity, "bad", StringComparison.Ordinal)
                            ? Theme.StatusBad : Theme.StatusWarn;
                        item.ActiveLinkColor = Theme.StatusBad;
                        item.Margin = new Padding(6, 4, 6, 4);
                        string target = alert.ModuleId;
                        item.Click += delegate { _main.OpenModule(target); };
                        _pnlAlerts.Controls.Add(item);
                        shown++;
                    }
                }
                _lblAlertsState.Text = shown == 0 ? "لا توجد تنبيهات لهذه الوحدة حاليًا." : "";
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmModuleHome.LoadAlerts");
                _lblAlertsState.Text = "تعذر تحميل التنبيهات.";
            }
        }
    }
}
