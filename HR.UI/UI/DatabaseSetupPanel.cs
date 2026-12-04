using System;
using System.Drawing;
using System.Windows.Forms;
using HR.Entities;

namespace HR.UI.UI
{
    /// <summary>
    /// Shared engine-selector + settings-fields panel used by both the
    /// first-run setup dialog and the admin settings dialog. Shows the
    /// Access fields or the PostgreSQL fields depending on the selected
    /// engine; raises CreateDatabaseRequested / EngineChanged so the owning
    /// form can run the BLL operations.
    /// </summary>
    internal class DatabaseSetupPanel : Panel
    {
        private ComboBox _cboEngine;
        private Panel _pnlAccess;
        private Panel _pnlPg;
        private TextBox _txtMdbPath;
        private TextBox _txtHost;
        private TextBox _txtPort;
        private TextBox _txtDatabase;
        private TextBox _txtUsername;
        private TextBox _txtPassword;
        private ComboBox _cboSsl;
        private TextBox _txtTimeout;
        private bool _loading;

        public event EventHandler CreateDatabaseRequested;
        public event EventHandler EngineChanged;

        public DatabaseSetupPanel()
        {
            Width = 540;
            Height = 320;

            Label lblEngine = new Label();
            lblEngine.Text = "\u0646\u0648\u0639 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a:";
            lblEngine.Location = new Point(0, 0);
            lblEngine.Size = new Size(300, 20);

            _cboEngine = new ComboBox();
            _cboEngine.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboEngine.Location = new Point(0, 22);
            _cboEngine.Size = new Size(300, 24);
            // Items, not DataSource binding: the panel is built before it joins a
            // form, so no BindingContext exists yet and a bound combo reports
            // Items.Count == 0 (SelectedIndex = 0 would throw). Index = EngineCode.
            _cboEngine.Items.Add("Microsoft Access (\u0645\u062d\u0644\u064a)");
            _cboEngine.Items.Add("PostgreSQL \u0645\u062d\u0644\u064a");
            _cboEngine.Items.Add("PostgreSQL \u0634\u0628\u0643\u0629");
            _cboEngine.SelectedIndexChanged += delegate
            {
                ShowEnginePanels();
                if (!_loading && EngineChanged != null)
                {
                    EngineChanged(this, EventArgs.Empty);
                }
            };

            _pnlAccess = BuildAccessPanel();
            _pnlPg = BuildPostgreSqlPanel();

            Controls.Add(lblEngine);
            Controls.Add(_cboEngine);
            Controls.Add(_pnlAccess);
            Controls.Add(_pnlPg);
            _loading = true;
            _cboEngine.SelectedIndex = 0;
            _loading = false;
            ShowEnginePanels();
        }

        private Panel BuildAccessPanel()
        {
            Panel panel = new Panel();
            panel.Location = new Point(0, 56);
            panel.Size = new Size(540, 104);

            Label lblMdb = new Label();
            lblMdb.Text = "\u0645\u0633\u0627\u0631 \u0645\u0644\u0641 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a:";
            lblMdb.Location = new Point(0, 0);
            lblMdb.Size = new Size(400, 20);

            _txtMdbPath = new TextBox();
            _txtMdbPath.Location = new Point(0, 22);
            _txtMdbPath.Size = new Size(380, 24);

            Button btnBrowse = new Button();
            btnBrowse.Text = "\u0627\u0633\u062a\u0639\u0631\u0627\u0636...";
            btnBrowse.Location = new Point(390, 20);
            btnBrowse.Size = new Size(140, 28);
            btnBrowse.Click += delegate
            {
                using (OpenFileDialog dialog = new OpenFileDialog())
                {
                    dialog.Filter = "\u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a Access (*.mdb)|*.mdb";
                    dialog.Title = "\u0627\u062e\u062a\u064a\u0627\u0631 \u0645\u0644\u0641 \u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a";
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        _txtMdbPath.Text = dialog.FileName;
                    }
                }
            };

            Button btnCreateFile = new Button();
            btnCreateFile.Text = "\u0625\u0646\u0634\u0627\u0621 \u0642\u0627\u0639\u062f\u0629 \u0628\u064a\u0627\u0646\u0627\u062a \u062c\u062f\u064a\u062f\u0629...";
            btnCreateFile.Location = new Point(0, 58);
            btnCreateFile.Size = new Size(260, 30);
            btnCreateFile.Click += delegate
            {
                if (CreateDatabaseRequested != null)
                {
                    CreateDatabaseRequested(this, EventArgs.Empty);
                }
            };

            panel.Controls.Add(lblMdb);
            panel.Controls.Add(_txtMdbPath);
            panel.Controls.Add(btnBrowse);
            panel.Controls.Add(btnCreateFile);
            return panel;
        }

        private Panel BuildPostgreSqlPanel()
        {
            Panel panel = new Panel();
            panel.Location = new Point(0, 56);
            panel.Size = new Size(540, 240);

            Label lblHost = FieldLabel("\u0627\u0644\u0633\u064a\u0631\u0641\u0631 (Host):", 0, 0);
            _txtHost = FieldText(0, 22, 240);

            Label lblPort = FieldLabel("\u0627\u0644\u0645\u0646\u0641\u0630:", 270, 0);
            _txtPort = FieldText(270, 22, 90);

            Label lblDatabase = FieldLabel("\u0642\u0627\u0639\u062f\u0629 \u0627\u0644\u0628\u064a\u0627\u0646\u0627\u062a:", 0, 62);
            _txtDatabase = FieldText(0, 84, 240);

            Label lblUsername = FieldLabel("\u0627\u0633\u0645 \u0627\u0644\u0645\u0633\u062a\u062e\u062f\u0645:", 270, 62);
            _txtUsername = FieldText(270, 84, 180);

            Label lblPassword = FieldLabel("\u0643\u0644\u0645\u0629 \u0627\u0644\u0645\u0631\u0648\u0631:", 0, 124);
            _txtPassword = FieldText(0, 146, 180);
            _txtPassword.UseSystemPasswordChar = true;

            Label lblSsl = FieldLabel("\u0648\u0636\u0639 SSL:", 270, 124);
            _cboSsl = new ComboBox();
            _cboSsl.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboSsl.Location = new Point(270, 146);
            _cboSsl.Size = new Size(140, 24);
            _cboSsl.Items.Add("Disable");
            _cboSsl.Items.Add("Allow");
            _cboSsl.Items.Add("Prefer");
            _cboSsl.Items.Add("Require");
            _cboSsl.Items.Add("VerifyCA");
            _cboSsl.Items.Add("VerifyFull");
            _cboSsl.SelectedIndex = 2;
            lblSsl.Location = new Point(270, 124);

            Label lblTimeout = FieldLabel("\u0645\u0647\u0644\u0629 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 (\u062b\u0627\u0646\u064a\u0629\u060c 0 = \u0627\u0641\u062a\u0631\u0627\u0636\u064a):", 0, 186);
            _txtTimeout = FieldText(0, 208, 90);
            _txtTimeout.Text = "15";

            panel.Controls.Add(lblHost);
            panel.Controls.Add(_txtHost);
            panel.Controls.Add(lblPort);
            panel.Controls.Add(_txtPort);
            panel.Controls.Add(lblDatabase);
            panel.Controls.Add(_txtDatabase);
            panel.Controls.Add(lblUsername);
            panel.Controls.Add(_txtUsername);
            panel.Controls.Add(lblPassword);
            panel.Controls.Add(_txtPassword);
            panel.Controls.Add(lblSsl);
            panel.Controls.Add(_cboSsl);
            panel.Controls.Add(lblTimeout);
            panel.Controls.Add(_txtTimeout);
            return panel;
        }

        private static Label FieldLabel(string caption, int x, int y)
        {
            Label label = new Label();
            label.Text = caption;
            label.AutoSize = false;
            label.Size = new Size(260, 20);
            label.Location = new Point(x, y);
            return label;
        }

        private static TextBox FieldText(int x, int y, int width)
        {
            TextBox text = new TextBox();
            text.Location = new Point(x, y);
            text.Size = new Size(width, 24);
            return text;
        }

        private void ShowEnginePanels()
        {
            bool isAccess = _cboEngine.SelectedIndex == 0;
            _pnlAccess.Visible = isAccess;
            _pnlPg.Visible = !isAccess;
        }

        public DatabaseSetupModel ReadModel()
        {
            DatabaseSetupModel model = new DatabaseSetupModel();
            model.EngineCode = _cboEngine.SelectedIndex;
            model.MdbPath = _txtMdbPath.Text.Trim();
            model.Host = _txtHost.Text.Trim();
            int port;
            model.Port = int.TryParse(_txtPort.Text.Trim(), out port) ? port : 0;
            model.DatabaseName = _txtDatabase.Text.Trim();
            model.Username = _txtUsername.Text.Trim();
            model.Password = _txtPassword.Text;
            model.SslMode = _cboSsl.SelectedItem == null ? string.Empty : _cboSsl.SelectedItem.ToString();
            int timeout;
            model.TimeoutSeconds = int.TryParse(_txtTimeout.Text.Trim(), out timeout) ? timeout : 0;
            return model;
        }

        public void LoadModel(DatabaseSetupModel model)
        {
            _loading = true;
            if (model != null)
            {
                _cboEngine.SelectedIndex = model.EngineCode >= 0 && model.EngineCode <= 2 ? model.EngineCode : 0;
                _txtMdbPath.Text = model.MdbPath ?? string.Empty;
                _txtHost.Text = model.Host ?? string.Empty;
                _txtPort.Text = model.Port > 0 ? model.Port.ToString() : string.Empty;
                _txtDatabase.Text = model.DatabaseName ?? string.Empty;
                _txtUsername.Text = model.Username ?? string.Empty;
                _txtPassword.Text = string.Empty;
                int sslIndex = _cboSsl.Items.IndexOf(model.SslMode ?? string.Empty);
                _cboSsl.SelectedIndex = sslIndex >= 0 ? sslIndex : 2;
                _txtTimeout.Text = model.TimeoutSeconds > 0 ? model.TimeoutSeconds.ToString() : string.Empty;
            }
            _loading = false;
            ShowEnginePanels();
        }

        /// <summary>Set by the owning form when the saved path should be prefilled.</summary>
        public string MdbPath
        {
            get { return _txtMdbPath.Text; }
            set { _txtMdbPath.Text = value ?? string.Empty; }
        }
    }
}
