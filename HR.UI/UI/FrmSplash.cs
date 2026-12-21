using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;

namespace HR.UI.UI
{
    /// <summary>
    /// Commercial splash screen: system name, version, last automatic backup date.
    /// Stays for a full 15 seconds with an animated loading logo (app icon + rotating
    /// spinner ring, drawn in code - no external image assets), an animated
    /// "loading" caption and a progress bar filling across the wait; shown before
    /// the login loop.
    /// </summary>
    public class FrmSplash : Form
    {
        /// <summary>Total splash duration in milliseconds (user request: 15 seconds).</summary>
        private const int SplashDurationMs = 15000;

        /// <summary>Panel with double buffering enabled so the rotating ring never flickers.</summary>
        private class BufferedPanel : Panel
        {
            public BufferedPanel()
            {
                DoubleBuffered = true;
            }
        }

        private readonly BufferedPanel _logoPanel = new BufferedPanel();
        private readonly Label _loadingLabel = new Label();
        private readonly ProgressBar _progress = new ProgressBar();
        private readonly Timer _animationTimer = new Timer();
        private readonly DateTime _startedAt = DateTime.UtcNow;
        private float _spinnerAngle;
        private int _dots;

        public FrmSplash()
        {
            Theme.Apply(this); // top-level dialog: mirrored RTL works here
            Icon = Theme.AppIcon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            ClientSize = new Size(560, 360);
            Theme.ApplyMinimumSize(this);
            BackColor = Theme.HeaderColor;

            Label title = new Label();
            title.Text = "Modern Time";
            title.Font = Theme.Font(24f);
            title.ForeColor = Color.White;
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleCenter;

            Label subtitle = new Label();
            subtitle.Text = "نظام إدارة الموارد البشرية والحضور والانصراف";
            subtitle.Font = Theme.Font(11f);
            subtitle.ForeColor = Theme.HeaderTextMuted;
            subtitle.Height = 34;
            subtitle.Dock = DockStyle.Bottom;
            subtitle.TextAlign = ContentAlignment.MiddleCenter;

            Label lastBackup = new Label();
            lastBackup.Text = "آخر نسخة احتياطية: " + DescribeLastBackup();
            lastBackup.Font = Theme.Font(8.75f);
            lastBackup.ForeColor = Theme.HeaderTextSubtle;
            lastBackup.Height = 24;
            lastBackup.Dock = DockStyle.Bottom;
            lastBackup.TextAlign = ContentAlignment.MiddleCenter;

            Label license = new Label();
            license.Text = DescribeLicense();
            license.Font = Theme.Font(8.75f);
            license.ForeColor = Theme.HeaderTextSubtle;
            license.Height = 22;
            license.Dock = DockStyle.Bottom;
            license.TextAlign = ContentAlignment.MiddleCenter;

            _loadingLabel.Font = Theme.Font(9.75f);
            _loadingLabel.ForeColor = Theme.HeaderTextMuted;
            _loadingLabel.Height = 26;
            _loadingLabel.Dock = DockStyle.Bottom;
            _loadingLabel.TextAlign = ContentAlignment.MiddleCenter;
            _loadingLabel.Text = "جارٍ التحميل";

            _progress.Height = 10;
            _progress.Dock = DockStyle.Bottom;
            _progress.Minimum = 0;
            _progress.Maximum = 100;
            _progress.Value = 0;

            _logoPanel.Height = 96;
            _logoPanel.Dock = DockStyle.Top;
            _logoPanel.BackColor = Theme.HeaderColor;
            _logoPanel.Paint += PaintLogo;

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(lastBackup);
            Controls.Add(license);
            Controls.Add(_loadingLabel);
            Controls.Add(_progress);

            Panel versionBand = new Panel();
            versionBand.Height = 30;
            versionBand.Dock = DockStyle.Bottom;
            versionBand.BackColor = Theme.HeaderBandDark;
            Label version = new Label();
            version.Dock = DockStyle.Fill;
            version.TextAlign = ContentAlignment.MiddleCenter;
            version.ForeColor = Color.White;
            version.Font = Theme.Font(8.75f);
            Version assemblyVersion = typeof(FrmAbout).Assembly.GetName().Version;
            version.Text = "الإصدار " + assemblyVersion.ToString(3);
            versionBand.Controls.Add(version);
            Controls.Add(versionBand);

            Controls.Add(_logoPanel);

            // one timer drives everything: spinner rotation, loading dots,
            // progress fill and the final close after exactly 15 seconds
            _animationTimer.Interval = 50;
            _animationTimer.Tick += OnAnimationTick;
            Shown += delegate { _animationTimer.Start(); };
            FormClosed += delegate { _animationTimer.Stop(); _animationTimer.Dispose(); };
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - _startedAt).TotalMilliseconds;
            if (elapsed >= SplashDurationMs)
            {
                _animationTimer.Stop();
                _progress.Value = 100;
                Close();
                return;
            }
            _spinnerAngle = (_spinnerAngle + 6f) % 360f;
            _dots = (_dots + 1) % 4;
            _loadingLabel.Text = "جارٍ التحميل" + new string('.', _dots == 0 ? 1 : _dots);
            int value = (int)(elapsed / SplashDurationMs * 100.0);
            if (value > 100)
            {
                value = 100;
            }
            if (value < 0)
            {
                value = 0;
            }
            if (value != _progress.Value)
            {
                _progress.Value = value;
            }
            _logoPanel.Invalidate();
        }

        /// <summary>Draws the loading logo: the app icon above a rotating ring segment,
        /// all painted in code so the splash needs no external image files.</summary>
        private void PaintLogo(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = _logoPanel.Width / 2;
            // the app icon (the "logo") centred in the upper half
            // (DrawIcon(Icon, Rectangle) is the overload that scales the icon to the box)
            int iconSize = Theme.Scale(44); // approved 7-c: logo drawing values follow the DPI scale
            g.DrawIcon(Theme.AppIcon, new Rectangle(cx - iconSize / 2, Theme.Scale(6), iconSize, iconSize));
            // rotating arc segment beneath it: the loading ring
            Rectangle bounds = new Rectangle(cx - Theme.Scale(19), iconSize + Theme.Scale(12), Theme.Scale(30), Theme.Scale(30));
            using (Pen track = new Pen(Color.FromArgb(70, Theme.HeaderTextMuted), Theme.Scale(4)))
            {
                g.DrawArc(track, bounds, 0f, 360f);
            }
            using (Pen spinner = new Pen(Theme.HeaderTextMuted, Theme.Scale(4)))
            {
                spinner.StartCap = LineCap.Round;
                spinner.EndCap = LineCap.Round;
                g.DrawArc(spinner, bounds, _spinnerAngle, 270f);
            }
        }

        private static string DescribeLastBackup()
        {
            try
            {
                System.Collections.Generic.List<BackupLog> log = BackupBLL.GetLog(1);
                if (log != null && log.Count > 0 && log[0].CreatedAt.HasValue)
                {
                    return "آخر نسخة احتياطية: " + log[0].CreatedAt.Value.ToString("yyyy-MM-dd HH:mm");
                }
            }
            catch (Exception)
            {
                // splash must never block startup - unknown backup date is fine here
            }
            return "آخر نسخة احتياطية: لا يوجد سجل";
        }

        /// <summary>One-line licence status (period agreed with the client company); empty when unknown - the splash must never block startup.</summary>
        private static string DescribeLicense()
        {
            try
            {
                return LicenseBLL.StatusLine();
            }
            catch (Exception)
            {
                // splash must never block startup - unknown licence state is fine here
                return string.Empty;
            }
        }
    }
}
