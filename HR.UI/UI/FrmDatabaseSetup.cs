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
    /// First-run database setup gate: shown by Program.Main before the login
    /// screen whenever no valid saved configuration exists. The user must
    /// save a working setup (Access or PostgreSQL) before entering the
    /// system; Cancel exits the application.
    /// </summary>
    internal class FrmDatabaseSetup : Form
    {
        private DatabaseSetupPanel _setupPanel;
        private Label _lblStatus;
        private Button _btnTest;
        private Button _btnInit;
        private Button _btnSave;

        public FrmDatabaseSetup()
        {
            Theme.Apply(this);
            Text = "إعداد قاعدة البيانات — التشغيل الأول";
            ClientSize = new Size(580, 540);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;

            Panel header = new Panel();
            header.Height = 44;
            Label lblTitle = new Label();
            lblTitle.Text = "إعداد قاعدة البيانات (مرة واحدة قبل أول استخدام)";
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            _setupPanel = new DatabaseSetupPanel();
            _setupPanel.Location = new Point(20, 56);
            _setupPanel.MdbPath = AppContext.DatabasePath;
            _setupPanel.EngineChanged += delegate { SetStatus(string.Empty, null); };
            _setupPanel.CreateDatabaseRequested += OnCreateClick;

            _lblStatus = new Label();
            _lblStatus.Location = new Point(20, 400);
            _lblStatus.Size = new Size(540, 56);
            _lblStatus.TextAlign = ContentAlignment.TopRight;

            _btnTest = new Button();
            _btnTest.Text = "اختبار الاتصال";
            _btnTest.Location = new Point(20, 480);
            _btnTest.Size = new Size(150, 34);
            _btnTest.Click += OnTestClick;
            Theme.StyleSecondaryButton(_btnTest);

            _btnInit = new Button();
            _btnInit.Text = "تهيئة قاعدة البيانات";
            _btnInit.Location = new Point(180, 480);
            _btnInit.Size = new Size(170, 34);
            _btnInit.Click += OnInitClick;
            Theme.StylePrimaryButton(_btnInit);

            _btnSave = new Button();
            _btnSave.Text = "حفظ الإعداد ومتابعة";
            _btnSave.Location = new Point(340, 480);
            _btnSave.Size = new Size(150, 34);
            _btnSave.Click += OnSaveClick;
            Theme.StyleSuccessButton(_btnSave);

            Button btnCancel = new Button();
            btnCancel.Text = "إلغاء";
            btnCancel.Location = new Point(496, 480);
            btnCancel.Size = new Size(64, 34);
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Click += delegate { Close(); };
            Theme.StyleSecondaryButton(btnCancel);

            Controls.Add(header);
            Controls.Add(_setupPanel);
            Controls.Add(_lblStatus);
            Controls.Add(_btnTest);
            Controls.Add(_btnInit);
            Controls.Add(_btnSave);
            Controls.Add(btnCancel);
            AcceptButton = _btnSave;
            CancelButton = btnCancel;

            SetStatus("اختر نوع قاعدة البيانات، ثم اختبر الاتصال قبل الحفظ.", Theme.StatusWarn);
        }

        private void OnTestClick(object sender, EventArgs e)
        {
            Theme.RunBusy(_btnTest, delegate
            {
                DatabaseSetupBLL.SetupResult result = DatabaseSetupBLL.TestConnection(_setupPanel.ReadModel());
                SetStatus(result.Message, result.Success ? Theme.StatusOk : Theme.StatusBad);
            });
        }

        private void OnInitClick(object sender, EventArgs e)
        {
            Theme.RunBusy(_btnInit, delegate
            {
                DatabaseSetupBLL.SetupResult result = DatabaseSetupBLL.Initialize(_setupPanel.ReadModel());
                if (!result.Success)
                {
                    SetStatus(result.Message, Theme.StatusBad);
                    return;
                }
                DatabaseSetupBLL.SetupResult verify = DatabaseSetupBLL.VerifyInstallation(_setupPanel.ReadModel());
                SetStatus(result.Message + " " + (verify.Success ? verify.Message : "\u0641\u062d\u0635 \u0627\u0644\u0633\u0644\u0627\u0645\u0629: " + verify.Message),
                    verify.Success ? Theme.StatusOk : Theme.StatusWarn);
            });
        }

        private void OnCreateClick(object sender, EventArgs e)
        {
            Theme.RunBusy(_setupPanel, delegate
            {
                DatabaseSetupModel model = _setupPanel.ReadModel();
                if (model.EngineCode == 0)
                {
                    using (SaveFileDialog dialog = new SaveFileDialog())
                    {
                        dialog.Filter = "\u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a Access (*.mdb)|*.mdb";
                        dialog.Title = "\u0625\u0646\u0634\u0627\u0621 \u0645\u0644\u0641 \u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a \u062c\u062f\u064a\u062f";
                        if (dialog.ShowDialog(this) != DialogResult.OK)
                        {
                            return;
                        }
                        model.MdbPath = dialog.FileName;
                        _setupPanel.MdbPath = dialog.FileName;
                    }
                }
                DatabaseSetupBLL.SetupResult result = DatabaseSetupBLL.CreateDatabase(model);
                SetStatus(result.Message, result.Success ? Theme.StatusOk : Theme.StatusBad);
            });
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            Theme.RunBusy(_btnSave, delegate
            {
                DatabaseSetupModel model = _setupPanel.ReadModel();
                System.Collections.Generic.List<string> problems = DatabaseSetupBLL.Validate(model);
                if (problems.Count > 0)
                {
                    SetStatus(string.Join(" ", problems.ToArray()), Theme.StatusBad);
                    return;
                }
                DatabaseSetupBLL.SetupResult test = DatabaseSetupBLL.TestConnection(model);
                if (!test.Success)
                {
                    SetStatus(test.Message, Theme.StatusBad);
                    return;
                }
                DatabaseSetupBLL.SetupResult save = DatabaseSetupBLL.SaveConfiguration(model);
                if (!save.Success)
                {
                    SetStatus(save.Message, Theme.StatusBad);
                    return;
                }
                SetStatus(save.Message, Theme.StatusOk);
                DialogResult = DialogResult.OK;
                Close();
            });
        }

        private void SetStatus(string message, Color? color)
        {
            _lblStatus.Text = message;
            _lblStatus.ForeColor = color ?? SystemColors.ControlText;
        }
    }
}
