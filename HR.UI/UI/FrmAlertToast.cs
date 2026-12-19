using System;
using System.Drawing;
using System.Windows.Forms;

namespace HR.UI.UI
{
    /// <summary>
    /// Non-intrusive in-app alert toast (G1): shown by the shell when the
    /// pending-alert count grows. Clicking it opens the alerts center; it
    /// auto-closes after a few seconds and never activates or steals focus.
    /// </summary>
    public class FrmAlertToast : Form
    {
        private const int AutoCloseSeconds = 8;
        private readonly Action _onOpen;
        private Timer _closeTimer;

        public FrmAlertToast(string message, Action onOpen)
        {
            _onOpen = onOpen;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            RightToLeft = RightToLeft.Yes;
            BackColor = Theme.HeaderColor;
            ClientSize = new Size(340, 54);
            Theme.ApplyMinimumSize(this);

            Label label = new Label();
            label.Text = message;
            label.ForeColor = Theme.HeaderTextColor;
            label.Font = Theme.Font(9.5f);
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.Click += delegate { OnOpenClick(); };
            Controls.Add(label);

            Click += delegate { OnOpenClick(); };

            _closeTimer = new Timer();
            _closeTimer.Interval = AutoCloseSeconds * 1000;
            _closeTimer.Tick += delegate { Close(); };
            _closeTimer.Start();
            FormClosed += delegate
            {
                if (_closeTimer != null)
                {
                    _closeTimer.Stop();
                    _closeTimer.Dispose();
                    _closeTimer = null;
                }
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000;
                return cp;
            }
        }

        private void OnOpenClick()
        {
            Close();
            if (_onOpen != null)
            {
                _onOpen();
            }
        }
    }
}
