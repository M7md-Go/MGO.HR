using System;
using System.Drawing;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;
using AppContext = HR.Helpers.AppContext;

namespace HR.UI.UI
{
    /// <summary>
    /// Admin dialog for changing the database engine / connection settings.
    /// Enforces the multi-database rules: the new connection is tested before
    /// saving, the user is warned that changing engines never migrates data
    /// and never deletes the old database, and every save is permission
    /// checked and audited inside DatabaseSetupBLL.
    /// </summary>
    internal class FrmDatabaseSettings : Form
    {
        private DatabaseSetupPanel _setupPanel;
        private Label _lblStatus;

        public FrmDatabaseSettings()
        {
            Theme.Apply(this);
            Text = "إعدادات قاعدة البيانات";
            ClientSize = new Size(580, 560);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;

            Panel header = new Panel();
            header.Height = 44;
            Label lblTitle = new Label();
            lblTitle.Text = "تغيير نوع قاعدة البيانات وإعدادات الاتصال";
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            _setupPanel = new DatabaseSetupPanel();
            _setupPanel.Location = new Point(20, 56);
            _setupPanel.EngineChanged += delegate { SetStatus(string.Empty, null); };

            Label lblWarning = new Label();
            lblWarning.Text = "تحذير: تغيير المحرك لا ينقل البيانات تلقائيًا ولا يحذف قاعدة البيانات القديمة؛ "
                + "استخدم أداة نقل البيانات المستقلة، واحتفظ بنسخة احتياطية قبل أي تغيير.";
            lblWarning.Location = new Point(20, 380);
            lblWarning.Size = new Size(540, 44);
            lblWarning.ForeColor = Theme.StatusWarn;

            _lblStatus = new Label();
            _lblStatus.Location = new Point(20, 428);
            _lblStatus.Size = new Size(540, 48);
            _lblStatus.TextAlign = ContentAlignment.TopRight;

            Button btnTest = new Button();
            btnTest.Text = "اختبار الاتصال";
            btnTest.Location = new Point(20, 496);
            btnTest.Size = new Size(150, 34);
            btnTest.Click += OnTestClick;
            Theme.StyleSecondaryButton(btnTest);

            Button btnSave = new Button();
            btnSave.Text = "حفظ الإعداد";
            btnSave.Location = new Point(340, 496);
            btnSave.Size = new Size(150, 34);
            btnSave.Click += OnSaveClick;
            Theme.StyleSuccessButton(btnSave);

            Button btnClose = new Button();
            btnClose.Text = "إغلاق";
            btnClose.Location = new Point(496, 496);
            btnClose.Size = new Size(64, 34);
            btnClose.DialogResult = DialogResult.Cancel;
            btnClose.Click += delegate { Close(); };
            Theme.StyleSecondaryButton(btnClose);

            Controls.Add(header);
            Controls.Add(_setupPanel);
            Controls.Add(lblWarning);
            Controls.Add(_lblStatus);
            Controls.Add(btnTest);
            Controls.Add(btnSave);
            Controls.Add(btnClose);
            CancelButton = btnClose;

            DatabaseSetupModel saved = DatabaseSetupBLL.LoadSavedConfiguration();
            if (saved == null)
            {
                saved = new DatabaseSetupModel();
                saved.EngineCode = 0;
                saved.MdbPath = AppContext.DatabasePath;
            }
            _setupPanel.LoadModel(saved);
            SetStatus(string.Empty, null);
        }

        private void OnTestClick(object sender, EventArgs e)
        {
            Theme.RunBusy(_setupPanel, delegate
            {
                try
                {
                    DatabaseSetupBLL.SetupResult result =
                        DatabaseSetupBLL.TestConnectionForSettings(_setupPanel.ReadModel());
                    SetStatus(result.Message, result.Success ? Theme.StatusOk : Theme.StatusBad);
                }
                catch (System.Security.SecurityException permission)
                {
                    Theme.ShowError(permission.Message);
                }
            });
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            Theme.RunBusy(_setupPanel, delegate
            {
                try
                {
                    if (!Theme.Confirm("سيتم حفظ إعداد قاعدة البيانات الجديد وتفعيله عند إعادة التشغيل.\n"
                        + "تأكيد: تغيير المحرك لا ينقل البيانات ولا يحذف قاعدة البيانات القديمة. هل تريد المتابعة؟"))
                    {
                        return;
                    }
                    DatabaseSetupBLL.SetupResult result =
                        DatabaseSetupBLL.SaveConfigurationForSettings(_setupPanel.ReadModel());
                    if (result.Success)
                    {
                        Theme.ShowInfo(result.Message + "\nيُفعَّل الإعداد الجديد عند إعادة تشغيل البرنامج.");
                        Close();
                        return;
                    }
                    SetStatus(result.Message, Theme.StatusBad);
                }
                catch (System.Security.SecurityException permission)
                {
                    Theme.ShowError(permission.Message);
                }
                catch (Exception unexpected)
                {
                    Logger.LogError(unexpected, "FrmDatabaseSettings.OnSaveClick");
                    Theme.ShowError("حدث خطأ أثناء حفظ إعدادات قاعدة البيانات.");
                }
            });
        }

        private void SetStatus(string message, Color? color)
        {
            _lblStatus.Text = message;
            _lblStatus.ForeColor = color ?? SystemColors.ControlText;
        }
    }
}
