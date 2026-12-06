using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using HR.BLL;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.UI.UI
{
    /// <summary>
    /// Developer licence manager, INSIDE the application: issue signed licence
    /// files (RSA-2048/SHA-256) without any external tooling, inspect/verify
    /// any licence file, generate fresh key pairs and grab this machine's code.
    /// The PRIVATE key is never embedded or persisted by the app - it is loaded
    /// from a local file (license-private.xml) the developer points at, so a
    /// client install can open this screen but cannot produce a licence the
    /// app accepts. Every issuing action is permission-gated (Settings.Manage).
    /// </summary>
    public class FrmLicenseManager : Form
    {
        private readonly ToolTip _tips = new ToolTip();

        // tab 1: issue
        private TextBox _txtLicensee;
        private TextBox _txtLicenseId;
        private TextBox _txtIssuedAt;
        private TextBox _txtExpiresAt;
        private TextBox _txtMachineCode;
        private TextBox _txtNotes;
        private TextBox _txtPrivateKeyPath;
        private Button _btnIssue;

        // tab 2: inspect
        private Label _lblInsSummary;
        private Label _lblInsLicensee;
        private Label _lblInsLicenseId;
        private Label _lblInsIssued;
        private Label _lblInsExpires;
        private Label _lblInsDays;
        private Label _lblInsMachine;
        private Button _btnInspect;

        // tab 3: keys
        private TextBox _txtPrivateXml;
        private TextBox _txtModulus;
        private TextBox _txtExponent;
        private Button _btnGenerate;

        public FrmLicenseManager()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied - RTL flow comes from the containers
            Text = "إدارة التراخيص (المطوّر)";
            ClientSize = new Size(780, 540);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "إدارة التراخيص — إصدار وفحص وتوليد مفاتيح بدون أي خطوات يدوية خارج البرنامج";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.TabPages.Add(BuildIssueTab());
            tabs.TabPages.Add(BuildInspectTab());
            tabs.TabPages.Add(BuildKeysTab());

            Controls.Add(tabs);
            Controls.Add(header);
        }

        // ---------------- tab 1: issue a signed licence ----------------

        private TabPage BuildIssueTab()
        {
            TabPage page = new TabPage("إصدار ترخيص");

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 3;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            table.BackColor = Color.White;
            table.Padding = new Padding(12, 10, 12, 10);
            table.AutoScroll = true;

            _txtLicensee = AddInputRow(table, 0, "المرخَّص له (الشركة) *:", null, null);
            _txtLicenseId = AddInputRow(table, 1, "رقم الترخيص:", "اتركه فارغًا للتوليد التلقائي MT-yyyyMMdd-HHmm", null);

            _txtIssuedAt = AddInputRow(table, 2, "تاريخ الإصدار:", "yyyy-MM-dd", null);
            _txtIssuedAt.Text = DateTime.Now.Date.ToString("yyyy-MM-dd");

            _txtExpiresAt = AddInputRow(table, 3, "تاريخ الانتهاء:", "yyyy-MM-dd — فارغ = غير محدود", null);

            Panel machinePanel = new Panel();
            machinePanel.Dock = DockStyle.Fill;
            machinePanel.Height = 30;
            machinePanel.Margin = new Padding(2, 6, 2, 2);
            _txtMachineCode = new TextBox();
            _txtMachineCode.Width = 190;
            _txtMachineCode.Left = 0;
            _txtMachineCode.Top = 2;
            _txtMachineCode.Font = Theme.Font(9.75f);
            machinePanel.Controls.Add(_txtMachineCode);
            Button btnThisMachine = new Button();
            btnThisMachine.Text = "رمز هذا الجهاز";
            btnThisMachine.Left = 198;
            btnThisMachine.Top = 1;
            btnThisMachine.Width = 130;
            btnThisMachine.Height = 27;
            btnThisMachine.Font = Theme.Font(8.75f);
            btnThisMachine.Click += delegate { _txtMachineCode.Text = LicenseBLL.CurrentMachineCode(); };
            _tips.SetToolTip(btnThisMachine, "يملأ رمز الجهاز الحالي — اترك الحقل فارغًا ليرخيص يعمل على أي جهاز");
            machinePanel.Controls.Add(btnThisMachine);
            AddRowToTable(table, 4, "رمز الجهاز:", machinePanel, null);

            _txtNotes = AddInputRow(table, 5, "ملاحظات:", null, null);

            // private key file: chosen from disk, never stored by the app
            Panel keyPanel = new Panel();
            keyPanel.Dock = DockStyle.Fill;
            keyPanel.Height = 30;
            keyPanel.Margin = new Padding(2, 6, 2, 2);
            _txtPrivateKeyPath = new TextBox();
            _txtPrivateKeyPath.ReadOnly = true;
            _txtPrivateKeyPath.Width = 320;
            _txtPrivateKeyPath.Left = 0;
            _txtPrivateKeyPath.Top = 2;
            _txtPrivateKeyPath.Font = Theme.Font(9f);
            string defaultKeyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, LicenseIssuerBLL.DefaultPrivateKeyFileName);
            if (File.Exists(defaultKeyPath))
            {
                _txtPrivateKeyPath.Text = defaultKeyPath;
            }
            keyPanel.Controls.Add(_txtPrivateKeyPath);
            Button btnBrowseKey = new Button();
            btnBrowseKey.Text = "استعراض…";
            btnBrowseKey.Left = 328;
            btnBrowseKey.Top = 1;
            btnBrowseKey.Width = 100;
            btnBrowseKey.Height = 27;
            btnBrowseKey.Font = Theme.Font(8.75f);
            btnBrowseKey.Click += OnBrowsePrivateKeyClick;
            keyPanel.Controls.Add(btnBrowseKey);
            AddRowToTable(table, 6, "المفتاح الخاص:", keyPanel, "ملف license-private.xml على جهاز المطوّر فقط — لا يُخزَّن داخل البرنامج ولا يُرسل للعميل أبدًا");

            _btnIssue = new Button();
            _btnIssue.Text = "توقيع وإصدار ملف الترخيص…";
            _btnIssue.Width = 240;
            _btnIssue.Height = 36;
            _btnIssue.Font = Theme.Font(10f);
            _btnIssue.Image = MenuIcons.For("license");
            _btnIssue.ImageAlign = ContentAlignment.MiddleLeft;
            _btnIssue.Margin = new Padding(2, 14, 2, 2);
            _btnIssue.Click += OnIssueClick;
            if (!AppContext.HasPermission("Settings.Manage"))
            {
                _btnIssue.Enabled = false;
                _tips.SetToolTip(_btnIssue, "يتطلب صلاحية: إدارة الإعدادات (Settings.Manage)");
            }
            table.Controls.Add(_btnIssue, 1, 7);

            Label lblHint = new Label();
            lblHint.Text = "سلّم ملف license.key الناتج للعميل — يضعه بجوار البرنامج أو يستورده من شاشة «الترخيص والتفعيل».";
            lblHint.Font = Theme.Font(8.75f);
            lblHint.ForeColor = Color.FromArgb(110, 120, 140);
            lblHint.Dock = DockStyle.Fill;
            lblHint.Margin = new Padding(2, 8, 2, 2);
            table.Controls.Add(lblHint, 1, 8);

            page.Controls.Add(table);
            return page;
        }

        // ---------------- tab 2: inspect / verify a licence file ----------------

        private TabPage BuildInspectTab()
        {
            TabPage page = new TabPage("فحص ملف ترخيص");

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 2;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.BackColor = Color.White;
            table.Padding = new Padding(12, 10, 12, 10);

            _btnInspect = new Button();
            _btnInspect.Text = "اختيار ملف ترخيص وفحصه…";
            _btnInspect.Width = 230;
            _btnInspect.Height = 34;
            _btnInspect.Font = Theme.Font(9.75f);
            _btnInspect.Margin = new Padding(2, 6, 2, 10);
            _btnInspect.Click += OnInspectClick;
            table.Controls.Add(_btnInspect, 1, 0);

            _lblInsSummary = AddDetailRow(table, 1, "النتيجة:");
            _lblInsLicensee = AddDetailRow(table, 2, "المرخَّص له:");
            _lblInsLicenseId = AddDetailRow(table, 3, "رقم الترخيص:");
            _lblInsIssued = AddDetailRow(table, 4, "تاريخ الإصدار:");
            _lblInsExpires = AddDetailRow(table, 5, "تاريخ الانتهاء:");
            _lblInsDays = AddDetailRow(table, 6, "الأيام المتبقية:");
            _lblInsMachine = AddDetailRow(table, 7, "ربط الجهاز:");

            page.Controls.Add(table);
            return page;
        }

        // ---------------- tab 3: generate a fresh key pair ----------------

        private TabPage BuildKeysTab()
        {
            TabPage page = new TabPage("توليد مفاتيح");

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 2;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.BackColor = Color.White;
            table.Padding = new Padding(12, 10, 12, 10);

            _btnGenerate = new Button();
            _btnGenerate.Text = "توليد زوج مفاتيح RSA-2048 جديد";
            _btnGenerate.Width = 250;
            _btnGenerate.Height = 34;
            _btnGenerate.Font = Theme.Font(9.75f);
            _btnGenerate.Margin = new Padding(2, 6, 2, 10);
            _btnGenerate.Click += OnGenerateKeysClick;
            table.Controls.Add(_btnGenerate, 1, 0);

            AddCaptionRow(table, 1, "المفتاح الخاص (سرّي للغاية — احفظه بدون اتصال ولا تكتبه في المستودع أبدًا):");
            _txtPrivateXml = new TextBox();
            _txtPrivateXml.Multiline = true;
            _txtPrivateXml.ReadOnly = true;
            _txtPrivateXml.ScrollBars = ScrollBars.Vertical;
            _txtPrivateXml.Dock = DockStyle.Fill;
            _txtPrivateXml.Height = 80;
            _txtPrivateXml.Margin = new Padding(2, 2, 2, 8);
            _txtPrivateXml.Font = Theme.Font(8.25f);
            table.Controls.Add(_txtPrivateXml, 1, 2);

            Button btnSavePrivate = new Button();
            btnSavePrivate.Text = "حفظ المفتاح الخاص…";
            btnSavePrivate.Width = 170;
            btnSavePrivate.Height = 30;
            btnSavePrivate.Font = Theme.Font(9f);
            btnSavePrivate.Margin = new Padding(2, 2, 2, 10);
            btnSavePrivate.Click += OnSavePrivateKeyClick;
            table.Controls.Add(btnSavePrivate, 1, 3);

            AddCaptionRow(table, 4, "Modulus (يُلصق في HR.BLL/LicenseKeys.cs ثم يُعاد بناء التطبيق):");
            _txtModulus = new TextBox();
            _txtModulus.Multiline = true;
            _txtModulus.ReadOnly = true;
            _txtModulus.ScrollBars = ScrollBars.Vertical;
            _txtModulus.Dock = DockStyle.Fill;
            _txtModulus.Height = 64;
            _txtModulus.Margin = new Padding(2, 2, 2, 4);
            _txtModulus.Font = Theme.Font(8.25f);
            table.Controls.Add(_txtModulus, 1, 5);

            Button btnCopyModulus = new Button();
            btnCopyModulus.Text = "نسخ Modulus";
            btnCopyModulus.Width = 130;
            btnCopyModulus.Height = 28;
            btnCopyModulus.Font = Theme.Font(8.75f);
            btnCopyModulus.Margin = new Padding(2, 2, 2, 8);
            btnCopyModulus.Click += delegate { CopyToClipboard(_txtModulus.Text, "Modulus"); };
            table.Controls.Add(btnCopyModulus, 1, 6);

            AddCaptionRow(table, 7, "Exponent (يُلصق في HR.BLL/LicenseKeys.cs):");
            _txtExponent = new TextBox();
            _txtExponent.ReadOnly = true;
            _txtExponent.Dock = DockStyle.Fill;
            _txtExponent.Margin = new Padding(2, 2, 2, 4);
            _txtExponent.Font = Theme.Font(8.25f);
            table.Controls.Add(_txtExponent, 1, 8);

            Button btnCopyExponent = new Button();
            btnCopyExponent.Text = "نسخ Exponent";
            btnCopyExponent.Width = 130;
            btnCopyExponent.Height = 28;
            btnCopyExponent.Font = Theme.Font(8.75f);
            btnCopyExponent.Margin = new Padding(2, 2, 2, 8);
            btnCopyExponent.Click += delegate { CopyToClipboard(_txtExponent.Text, "Exponent"); };
            table.Controls.Add(btnCopyExponent, 1, 9);

            AddCaptionRow(table, 10, "بعد تبديل المفاتيح: حدّث عيّنة الاختبارات (LC1) بترخيص جديد موقَّع بالمفتاح الجديد من هذه الشاشة.");

            page.Controls.Add(table);
            return page;
        }

        // ---------------- actions ----------------

        private void OnBrowsePrivateKeyClick(object sender, EventArgs args)
        {
            try
            {
                using (OpenFileDialog dialog = new OpenFileDialog())
                {
                    dialog.Title = "اختيار ملف المفتاح الخاص";
                    dialog.Filter = "مفاتيح RSA (*.xml)|*.xml|كل الملفات (*.*)|*.*";
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        _txtPrivateKeyPath.Text = dialog.FileName;
                    }
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLicenseManager browse private key");
                Theme.ShowError("تعذّر اختيار الملف: " + unexpected.Message);
            }
        }

        private void OnIssueClick(object sender, EventArgs args)
        {
            try
            {
                string privateKeyXml = ReadPrivateKeyXml();
                if (privateKeyXml == null)
                {
                    return;
                }
                DateTime? issuedAt = ParseOptionalDate(_txtIssuedAt.Text, "تاريخ الإصدار");
                if (_txtIssuedAt.Text.Trim().Length > 0 && issuedAt == null)
                {
                    return; // message already shown
                }
                DateTime? expiresAt = ParseOptionalDate(_txtExpiresAt.Text, "تاريخ الانتهاء");
                if (_txtExpiresAt.Text.Trim().Length > 0 && expiresAt == null)
                {
                    return; // message already shown
                }
                string machineCode = _txtMachineCode.Text.Trim();
                if (!LicenseIssuerBLL.IsValidMachineCodeFormat(machineCode))
                {
                    Theme.ShowError("رمز الجهاز يجب أن يكون بصيغة XXXX-XXXX-XXXX-XXXX (أو فارغًا للعمل على أي جهاز).");
                    return;
                }

                string licenceText = null;
                Theme.RunBusy(_btnIssue, delegate
                {
                    licenceText = LicenseIssuerBLL.IssueSignedLicense(privateKeyXml,
                        _txtLicenseId.Text, _txtLicensee.Text, issuedAt, expiresAt, machineCode, _txtNotes.Text);
                });

                using (SaveFileDialog dialog = new SaveFileDialog())
                {
                    dialog.Title = "حفظ ملف الترخيص";
                    dialog.FileName = "license.key";
                    dialog.Filter = "ملفات الترخيص (*.key)|*.key|كل الملفات (*.*)|*.*";
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                    File.WriteAllText(dialog.FileName, licenceText, new UTF8Encoding(false));
                }

                // self-check: the issued file must verify against the embedded key
                LicenseInspection check = LicenseIssuerBLL.Inspect(licenceText, LicenseBLL.CurrentMachineCode());
                Theme.ShowInfo("تم إصدار ملف الترخيص وتوقيعه بنجاح"
                    + (check.SignatureValid ? " (تم التحقق منه بالمفتاح المضمّن ✓)." : ".")
                    + "\nسلّم الملف للعميل مع تعليمات الشاشة «الترخيص والتفعيل».");
            }
            catch (BusinessException denied)
            {
                Theme.ShowError(denied.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLicenseManager issue licence");
                Theme.ShowError("تعذّر إصدار الترخيص: " + unexpected.Message);
            }
        }

        private void OnInspectClick(object sender, EventArgs args)
        {
            try
            {
                using (OpenFileDialog dialog = new OpenFileDialog())
                {
                    dialog.Title = "اختيار ملف الترخيص للفحص";
                    dialog.Filter = "ملفات الترخيص (*.key;*.txt)|*.key;*.txt|كل الملفات (*.*)|*.*";
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                    string text = File.ReadAllText(dialog.FileName, Encoding.UTF8);
                    Theme.RunBusy(_btnInspect, delegate
                    {
                        LicenseInspection result = LicenseIssuerBLL.Inspect(text, LicenseBLL.CurrentMachineCode());
                        ShowInspection(result);
                    });
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLicenseManager inspect licence");
                Theme.ShowError("تعذّر فحص الملف: " + unexpected.Message);
            }
        }

        private void ShowInspection(LicenseInspection result)
        {
            if (result.SummaryError != null)
            {
                _lblInsSummary.Text = "غير موثوق ✗ — " + result.SummaryError;
                _lblInsSummary.ForeColor = Color.FromArgb(160, 40, 40);
                _lblInsLicensee.Text = "—";
                _lblInsLicenseId.Text = "—";
                _lblInsIssued.Text = "—";
                _lblInsExpires.Text = "—";
                _lblInsDays.Text = "—";
                _lblInsMachine.Text = "—";
                return;
            }
            bool fullyValid = result.MachineMatches && result.NotExpired;
            _lblInsSummary.Text = fullyValid
                ? "ملف موقَّع صحيح وسارٍ على هذا الجهاز ✓"
                : "ملف موقَّع صحيح لكنه غير سارٍ هنا ✗";
            _lblInsSummary.ForeColor = fullyValid ? Color.FromArgb(30, 120, 60) : Color.FromArgb(170, 110, 20);
            _lblInsLicensee.Text = NullSafe(result.Info.Licensee);
            _lblInsLicenseId.Text = NullSafe(result.Info.LicenseId);
            _lblInsIssued.Text = result.Info.IssuedAt == null ? "—" : result.Info.IssuedAt.Value.ToString("yyyy-MM-dd");
            _lblInsExpires.Text = result.Info.ExpiresAt == null ? "غير محدود" : result.Info.ExpiresAt.Value.ToString("yyyy-MM-dd");
            _lblInsDays.Text = result.DaysRemaining == null
                ? "غير محدود"
                : (result.DaysRemaining.Value >= 0
                    ? result.DaysRemaining.Value.ToString()
                    : "انقضى (" + (-result.DaysRemaining.Value) + " يوم)");
            _lblInsMachine.Text = string.IsNullOrEmpty(result.Info.MachineCode)
                ? "يعمل على أي جهاز"
                : (result.MachineMatches
                    ? "مرتبط بهذا الجهاز ✓ (" + result.Info.MachineCode + ")"
                    : "مرتبط بجهاز آخر ✗ (" + result.Info.MachineCode + ")");
        }

        private void OnGenerateKeysClick(object sender, EventArgs args)
        {
            try
            {
                string privateXml = null;
                string modulusBase64 = null;
                string exponentBase64 = null;
                Theme.RunBusy(_btnGenerate, delegate
                {
                    LicenseIssuerBLL.GenerateKeyPair(out privateXml, out modulusBase64, out exponentBase64);
                });
                _txtPrivateXml.Text = privateXml;
                _txtModulus.Text = modulusBase64;
                _txtExponent.Text = exponentBase64;
                Theme.ShowInfo("تم توليد زوج مفاتيح جديد.\n\nاحفظ المفتاح الخاص في مكان آمن بدون اتصال، ثم الصق Modulus وExponent في HR.BLL/LicenseKeys.cs وأعد بناء التطبيق — وإلا ستبقى النسخة الحالية تتحقق بالمفتاح القديم.");
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLicenseManager generate keys");
                Theme.ShowError("تعذّر توليد المفاتيح: " + unexpected.Message);
            }
        }

        private void OnSavePrivateKeyClick(object sender, EventArgs args)
        {
            try
            {
                if (_txtPrivateXml.Text.Trim().Length == 0)
                {
                    Theme.ShowError("لا يوجد مفتاح مولَّد — اضغط «توليد زوج مفاتيح RSA-2048 جديد» أولًا.");
                    return;
                }
                using (SaveFileDialog dialog = new SaveFileDialog())
                {
                    dialog.Title = "حفظ المفتاح الخاص";
                    dialog.FileName = "license-private.xml";
                    dialog.Filter = "مفاتيح RSA (*.xml)|*.xml";
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                    File.WriteAllText(dialog.FileName, _txtPrivateXml.Text, new UTF8Encoding(false));
                    Theme.ShowInfo("تم حفظ المفتاح الخاص.\n\nحافظ عليه سرّيًا: لا يُكتب في المستودع العام أبدًا ولا يُشارك مع أي شخص.");
                }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLicenseManager save private key");
                Theme.ShowError("تعذّر حفظ المفتاح: " + unexpected.Message);
            }
        }

        // ---------------- helpers ----------------

        private string ReadPrivateKeyXml()
        {
            string path = _txtPrivateKeyPath.Text.Trim();
            if (path.Length == 0)
            {
                Theme.ShowError("حدّد ملف المفتاح الخاص (" + LicenseIssuerBLL.DefaultPrivateKeyFileName + ") أولًا.");
                return null;
            }
            if (!File.Exists(path))
            {
                Theme.ShowError("ملف المفتاح الخاص غير موجود: " + path);
                return null;
            }
            string xml = File.ReadAllText(path, Encoding.UTF8);
            if (!LicenseIssuerBLL.IsPrivateKeyXml(xml))
            {
                Theme.ShowError("الملف المحدد ليس مفتاحًا خاصًا صالحًا (يجب أن يحتوي RSAKeyValue الكاملة).");
                return null;
            }
            return xml;
        }

        private DateTime? ParseOptionalDate(string raw, string fieldName)
        {
            string text = (raw ?? "").Trim();
            if (text.Length == 0)
            {
                return null;
            }
            DateTime? parsed = LicenseBLL.ParseDate(text);
            if (parsed == null)
            {
                Theme.ShowError(fieldName + " يجب أن يكون بصيغة yyyy-MM-dd.");
            }
            return parsed;
        }

        private void CopyToClipboard(string value, string what)
        {
            try
            {
                Clipboard.SetText(value ?? "");
                Theme.ShowInfo("تم نسخ " + what + " إلى الحافظة.");
            }
            catch (Exception clipboardError)
            {
                Logger.LogError(clipboardError, "FrmLicenseManager copy " + what);
            }
        }

        private static TextBox AddInputRow(TableLayoutPanel table, int row, string caption, string hint, string tip)
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.Height = 30;
            panel.Margin = new Padding(2, 6, 2, 2);
            TextBox input = new TextBox();
            input.Width = 340;
            input.Left = 0;
            input.Top = 2;
            input.Font = Theme.Font(9.75f);
            panel.Controls.Add(input);
            if (hint != null)
            {
                Label lblHint = new Label();
                lblHint.Text = hint;
                lblHint.Left = 350;
                lblHint.Top = 6;
                lblHint.Width = 260;
                lblHint.Font = Theme.Font(8.25f);
                lblHint.ForeColor = Color.FromArgb(110, 120, 140);
                panel.Controls.Add(lblHint);
            }
            AddRowToTable(table, row, caption, panel, tip);
            return input;
        }

        private static void AddRowToTable(TableLayoutPanel table, int row, string caption, Control value, string tip)
        {
            Label label = new Label();
            label.Text = caption;
            label.Font = Theme.Font(9.75f);
            label.ForeColor = Theme.HeaderTextColor;
            label.TextAlign = ContentAlignment.TopLeft;
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(2, 10, 2, 2);
            table.Controls.Add(label, 0, row);
            value.Margin = new Padding(2, 6, 2, 2);
            table.Controls.Add(value, 1, row);
            table.SetColumnSpan(value, table.ColumnCount - 1);
        }

        private static Label AddDetailRow(TableLayoutPanel table, int row, string caption)
        {
            Label label = new Label();
            label.Text = caption;
            label.Font = Theme.Font(9.75f);
            label.ForeColor = Theme.HeaderTextColor;
            label.TextAlign = ContentAlignment.TopLeft;
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(2, 10, 2, 2);
            table.Controls.Add(label, 0, row);

            Label value = new Label();
            value.Text = "—";
            value.Font = Theme.Font(9.75f);
            value.ForeColor = Color.FromArgb(40, 52, 70);
            value.TextAlign = ContentAlignment.TopLeft;
            value.Dock = DockStyle.Fill;
            value.Margin = new Padding(2, 10, 2, 2);
            table.Controls.Add(value, 1, row);
            return value;
        }

        private static void AddCaptionRow(TableLayoutPanel table, int row, string caption)
        {
            Label label = new Label();
            label.Text = caption;
            label.Font = Theme.Font(8.75f);
            label.ForeColor = Color.FromArgb(110, 120, 140);
            label.TextAlign = ContentAlignment.TopLeft;
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(2, 8, 2, 2);
            table.Controls.Add(label, 1, row);
        }

        private static string NullSafe(string value)
        {
            return string.IsNullOrEmpty(value) ? "—" : value;
        }
    }
}
