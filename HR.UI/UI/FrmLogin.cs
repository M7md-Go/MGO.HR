using System;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.UI.UI
{
    /// <summary>Login screen (rule 21/W4): SHA-256 verification handled in UserBLL.</summary>
    public class FrmLogin : Form
    {
        private TextBox _txtUsername;
        private TextBox _txtPassword;
        private Button _btnLogin;
        private Button _btnClose;
        private Panel _header;

        public FrmLogin()
        {
            Theme.Apply(this);
            Text = "تسجيل الدخول";
            Icon = Theme.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(400, 230);
            Theme.ApplyMinimumSize(this);

            _header = new Panel();
            Label lblBrand = new Label();
            lblBrand.Text = "Modern Time";
            lblBrand.ForeColor = Theme.HeaderTextColor;
            lblBrand.Font = Theme.Font(14f);
            lblBrand.Dock = DockStyle.Fill;
            lblBrand.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(_header);
            _header.Controls.Add(lblBrand);
            _header.Dock = DockStyle.Top;

            Label lblUser = new Label();
            lblUser.Text = "اسم المستخدم:";
            Theme.StyleFieldLabel(lblUser);
            // approved 7-b: the mirrored form flips alignment - TopLeft renders
            // at the visual right edge, exactly where the old absolute layout
            // placed the label column.
            lblUser.TextAlign = ContentAlignment.TopLeft;

            _txtUsername = new TextBox();
            _txtUsername.RightToLeft = RightToLeft.No;
            _txtUsername.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            Theme.StyleInput(_txtUsername);

            Label lblPassword = new Label();
            lblPassword.Text = "كلمة المرور:";
            Theme.StyleFieldLabel(lblPassword);
            lblPassword.TextAlign = ContentAlignment.TopLeft;

            _txtPassword = new TextBox();
            _txtPassword.PasswordChar = '●';
            _txtPassword.RightToLeft = RightToLeft.No;
            _txtPassword.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            Theme.StyleInput(_txtPassword);

            _btnLogin = new Button();
            _btnLogin.Text = "دخول";
            Theme.StylePrimaryButton(_btnLogin);
            _btnLogin.Width = 105;
            _btnLogin.Click += OnLoginClick;

            _btnClose = new Button();
            _btnClose.Text = "إغلاق";
            Theme.StyleSecondaryButton(_btnClose);
            _btnClose.Width = 105;
            _btnClose.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            AcceptButton = _btnLogin;
            CancelButton = _btnClose;

            // approved 7-b layout: absolute positions are replaced by a
            // two-column table (label 110px / input stretch) so the dialog
            // survives font and DPI changes. The mirrored form orders column
            // zero at the right edge - same visual sides as before. Row
            // heights and paddings reproduce the previous geometry
            // (fields at y=67/107, buttons at y=160).
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowCount = 4;
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 23)); // breathing room below the header
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            grid.Padding = new Padding(20, 0, 20, 8);
            grid.Controls.Add(lblUser, 0, 1);
            grid.Controls.Add(_txtUsername, 1, 1);
            grid.Controls.Add(lblPassword, 0, 2);
            grid.Controls.Add(_txtPassword, 1, 2);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            // LeftToRight flow + inherited RTL reversal: the login button
            // lands at the right edge, matching the old button order.
            buttons.FlowDirection = FlowDirection.LeftToRight;
            buttons.WrapContents = false;
            buttons.AutoSize = true;
            buttons.Margin = new Padding(0, 10, 0, 0);
            buttons.Controls.Add(_btnLogin);
            buttons.Controls.Add(_btnClose);
            grid.Controls.Add(buttons, 1, 3);

            // explicit tab order: username -> password -> login -> close
            _txtUsername.TabIndex = 0;
            _txtPassword.TabIndex = 1;
            _btnLogin.TabIndex = 2;
            _btnClose.TabIndex = 3;

            Controls.Add(grid);
            Controls.Add(_header);
        }

        private void OnLoginClick(object sender, EventArgs args)
        {
            try
            {
                string enteredPassword = _txtPassword.Text;
                User user = UserBLL.Login(_txtUsername.Text, enteredPassword);
                _txtPassword.Clear();

                // S-01: no default/flagged password reaches the application
                // shell — the change dialog is mandatory and blocking.
                if (user.MustChangePassword == true)
                {
                    Theme.ShowInfo("كلمة المرور الحالية افتراضية أو معلَّمة للتغيير الإلزامي —\nيجب تعيين كلمة مرور جديدة قبل الدخول إلى النظام.");
                    using (FrmChangePassword change = new FrmChangePassword(enteredPassword))
                    {
                        change.ShowDialog(this);
                    }
                    if (UserBLL.MustStillChangePassword(user.UserId))
                    {
                        AppContext.ClearSession();
                        Theme.ShowError("لم تُنجَز عملية تغيير كلمة المرور — لن يُسمح بالدخول بكلمة المرور الافتراضية.");
                        return;
                    }
                }

                Theme.ShowInfo("مرحبًا " + (string.IsNullOrEmpty(user.FullName) ? user.Username : user.FullName));
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLogin.OnLoginClick");
                Theme.ShowError("حدث خطأ أثناء تسجيل الدخول. تم حفظ التفاصيل في ملف السجلات.");
            }
        }
    }
}
