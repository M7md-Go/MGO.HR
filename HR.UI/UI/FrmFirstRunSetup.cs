using System;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Helpers;

namespace HR.UI.UI
{
    public class FrmFirstRunSetup : Form
    {
        private TextBox _txtFullName;
        private TextBox _txtPassword;
        private TextBox _txtConfirm;

        public FrmFirstRunSetup()
        {
            Theme.Apply(this);
            Text = "إعداد أول تشغيل — حساب المسؤول";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = false;
            ClientSize = new Size(500, 300);

            Label intro = new Label();
            intro.Text = "لا توجد مستخدمون. أنشئ حساب المسؤول أولًا باختيار كلمة مرور.";
            intro.Location = new Point(20, 18);
            intro.Size = new Size(460, 40);
            intro.RightToLeft = RightToLeft.Yes;
            Controls.Add(intro);

            Label username = new Label();
            username.Text = "اسم المستخدم: admin";
            username.Location = new Point(20, 62);
            username.Size = new Size(460, 22);
            username.RightToLeft = RightToLeft.Yes;
            Controls.Add(username);

            _txtFullName = AddField("الاسم الكامل:", 92, false);
            _txtPassword = AddField("كلمة المرور:", 137, true);
            _txtConfirm = AddField("تأكيد كلمة المرور:", 182, true);

            Button save = new Button();
            save.Text = "إنشاء الحساب";
            save.Location = new Point(250, 235);
            save.Size = new Size(130, 32);
            save.Click += OnSaveClick;
            Controls.Add(save);
            AcceptButton = save;

            Button cancel = new Button();
            cancel.Text = "إلغاء";
            cancel.Location = new Point(110, 235);
            cancel.Size = new Size(130, 32);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            CancelButton = cancel;
        }

        private TextBox AddField(string caption, int top, bool secret)
        {
            Label label = new Label();
            label.Text = caption;
            label.Location = new Point(20, top + 4);
            label.Size = new Size(150, 22);
            label.RightToLeft = RightToLeft.Yes;
            Controls.Add(label);

            TextBox field = new TextBox();
            field.Location = new Point(180, top);
            field.Size = new Size(280, 26);
            field.RightToLeft = secret ? RightToLeft.No : RightToLeft.Yes;
            if (secret)
            {
                field.PasswordChar = '●';
            }
            Controls.Add(field);
            return field;
        }

        private void OnSaveClick(object sender, EventArgs args)
        {
            try
            {
                if (!string.Equals(_txtPassword.Text, _txtConfirm.Text, StringComparison.Ordinal))
                {
                    Theme.ShowError("كلمة المرور وتأكيدها غير متطابقين.");
                    DialogResult = DialogResult.None;
                    return;
                }
                UserBLL.CreateFirstAdmin(_txtFullName.Text, _txtPassword.Text);
                Theme.ShowInfo("تم إنشاء حساب المسؤول بنجاح. يمكنك الآن تسجيل الدخول.");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
                DialogResult = DialogResult.None;
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmFirstRunSetup.OnSaveClick");
                Theme.ShowError("تعذر إنشاء حساب المسؤول. تم حفظ التفاصيل في السجلات.");
                DialogResult = DialogResult.None;
            }
        }
    }
}
