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
    /// Licence screen: shows the current signed-licence state (licensee, id,
    /// issue/expiry dates, days remaining, source) and THIS machine's code so
    /// the developer can issue a machine-bound licence. Importing a licence
    /// file verifies the RSA signature BEFORE anything is stored and is
    /// permission-gated in LicenseBLL (Settings.Manage, audited). This form
    /// only collects input and displays state.
    /// </summary>
    public class FrmLicense : Form
    {
        private Label _lblStatus;
        private Label _lblLicensee;
        private Label _lblLicenseId;
        private Label _lblIssued;
        private Label _lblExpires;
        private Label _lblDays;
        private Label _lblSource;
        private TextBox _txtMachineCode;
        private Button _btnImport;
        private Button _btnCopy;
        private Button _btnRefresh;
        private readonly ToolTip _tips = new ToolTip();

        public FrmLicense()
        {
            Theme.Apply(this, false); // MDI child: mirrored layout is not applied - RTL flow comes from the containers
            Text = "الترخيص والتفعيل";
            ClientSize = new Size(720, 480);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "الترخيص والتفعيل — النظام يعمل بملف ترخيص موقَّع رقميًا من المطوّر";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 56;
            toolbar.BackColor = Theme.ToolbarColor;
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.WrapContents = false;
            toolbar.Padding = new Padding(6, 10, 6, 4);

            bool canManage = AppContext.HasPermission("Settings.Manage");

            _btnImport = new Button();
            _btnImport.Text = "استيراد ملف ترخيص…";
            _btnImport.Width = 160;
            _btnImport.Height = 32;
            _btnImport.Font = Theme.Font(9.5f);
            _btnImport.Image = MenuIcons.For("license");
            _btnImport.ImageAlign = ContentAlignment.MiddleLeft;
            _btnImport.Enabled = canManage;
            _btnImport.Click += OnImportClick;
            Theme.StyleSecondaryButton(_btnImport);
            if (!canManage)
            {
                _tips.SetToolTip(_btnImport, "يتطلب صلاحية: إدارة الإعدادات (Settings.Manage)");
            }
            toolbar.Controls.Add(_btnImport);

            _btnRefresh = new Button();
            _btnRefresh.Text = "تحديث";
            _btnRefresh.Width = 90;
            _btnRefresh.Height = 32;
            _btnRefresh.Font = Theme.Font(9.5f);
            _btnRefresh.Click += delegate { RefreshState(); };
            Theme.StyleSecondaryButton(_btnRefresh);
            toolbar.Controls.Add(_btnRefresh);

            TableLayoutPanel details = new TableLayoutPanel();
            details.Dock = DockStyle.Top;
            details.AutoScroll = false;
            details.ColumnCount = 2;
            details.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            details.BackColor = Color.White;
            details.Padding = new Padding(14, 12, 14, 12);
            details.Height = 300;

            _lblStatus = AddRow(details, "الحالة:");
            _lblLicensee = AddRow(details, "المرخَّص له:");
            _lblLicenseId = AddRow(details, "رقم الترخيص:");
            _lblIssued = AddRow(details, "تاريخ الإصدار:");
            _lblExpires = AddRow(details, "تاريخ الانتهاء:");
            _lblDays = AddRow(details, "الأيام المتبقية:");
            _lblSource = AddRow(details, "مصدر الترخيص:");

            Label lblMachine = new Label();
            lblMachine.Text = "رمز هذا الجهاز:";
            lblMachine.Font = Theme.Font(9.75f);
            lblMachine.ForeColor = Theme.BodyTextColor;
            lblMachine.TextAlign = ContentAlignment.TopLeft;
            lblMachine.Dock = DockStyle.Fill;
            lblMachine.Margin = new Padding(2, 10, 2, 2);
            details.Controls.Add(lblMachine, 0, 7);

            Panel machinePanel = new Panel();
            machinePanel.Dock = DockStyle.Fill;
            machinePanel.Height = 34;
            machinePanel.Margin = new Padding(2, 6, 2, 2);

            _txtMachineCode = new TextBox();
            _txtMachineCode.ReadOnly = true;
            _txtMachineCode.Width = 190;
            _txtMachineCode.Left = 0;
            _txtMachineCode.Top = 2;
            _txtMachineCode.Font = Theme.Font(10.5f);
            _txtMachineCode.BackColor = Color.White;
            machinePanel.Controls.Add(_txtMachineCode);

            _btnCopy = new Button();
            _btnCopy.Text = "نسخ الرمز";
            _btnCopy.Left = 200;
            _btnCopy.Top = 1;
            _btnCopy.Width = 96;
            _btnCopy.Height = 27;
            _btnCopy.Font = Theme.Font(8.75f);
            _btnCopy.Click += delegate
            {
                try
                {
                    Clipboard.SetText(_txtMachineCode.Text);
                    Theme.ShowInfo("تم نسخ رمز الجهاز. أرسله للمطوّر لإصدار ترخيص مرتبط بهذا الجهاز.");
                }
                catch (Exception clipboardError)
                {
                    Logger.LogError(clipboardError, "FrmLicense copy machine code");
                }
            };
            Theme.StyleSecondaryButton(_btnCopy);
            machinePanel.Controls.Add(_btnCopy);
            details.Controls.Add(machinePanel, 1, 7);
            details.RowCount = 8;

            Controls.Add(details);
            Controls.Add(toolbar);
            Controls.Add(header);

            RefreshState();
        }

        private static Label AddRow(TableLayoutPanel table, string caption)
        {
            Label label = new Label();
            label.Text = caption;
            label.Font = Theme.Font(9.75f);
            label.ForeColor = Theme.BodyTextColor;
            label.TextAlign = ContentAlignment.TopLeft;
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(2, 10, 2, 2);
            table.Controls.Add(label);

            Label value = new Label();
            value.Font = Theme.Font(9.75f);
            value.ForeColor = Theme.LicenseValueText;
            value.TextAlign = ContentAlignment.TopLeft;
            value.Dock = DockStyle.Fill;
            value.Margin = new Padding(2, 10, 2, 2);
            table.Controls.Add(value);
            return value;
        }

        private void RefreshState()
        {
            LicenseState state = LicenseBLL.Evaluate();
            _txtMachineCode.Text = state.MachineCode;

            switch (state.Status)
            {
                case LicenseStatus.Valid:
                    _lblStatus.Text = "سارٍ ✓";
                    break;
                case LicenseStatus.Expired:
                    _lblStatus.Text = "منتهٍ ✗";
                    break;
                case LicenseStatus.WrongMachine:
                    _lblStatus.Text = "مرتبط بجهاز آخر ✗";
                    break;
                case LicenseStatus.Invalid:
                    _lblStatus.Text = "ملف غير صالح ✗";
                    break;
                default:
                    _lblStatus.Text = "غير مُرخَّص ✗";
                    break;
            }

            if (state.Info != null)
            {
                _lblLicensee.Text = NullSafe(state.Info.Licensee);
                _lblLicenseId.Text = NullSafe(state.Info.LicenseId);
                _lblIssued.Text = state.Info.IssuedAt == null ? "—" : state.Info.IssuedAt.Value.ToString("yyyy-MM-dd");
                _lblExpires.Text = state.Info.ExpiresAt == null ? "غير محدود" : state.Info.ExpiresAt.Value.ToString("yyyy-MM-dd");
            }
            else
            {
                _lblLicensee.Text = "—";
                _lblLicenseId.Text = "—";
                _lblIssued.Text = "—";
                _lblExpires.Text = "—";
            }
            _lblDays.Text = state.DaysRemaining == null
                ? (state.Status == LicenseStatus.Valid ? "غير محدود" : "—")
                : (state.DaysRemaining.Value >= 0
                    ? state.DaysRemaining.Value.ToString()
                    : "انقضى (" + (-state.DaysRemaining.Value) + " يوم)");
            _lblSource.Text = DescribeSource(state);
        }

        private static string DescribeSource(LicenseState state)
        {
            if (state.Info == null && state.Status == LicenseStatus.Unlicensed)
            {
                return "لا يوجد — ضع license.key بجوار البرنامج أو استورد ملف ترخيص";
            }
            return "ملف الترخيص (موقَّع من المطوّر)";
        }

        private static string NullSafe(string value)
        {
            return string.IsNullOrEmpty(value) ? "—" : value;
        }

        private void OnImportClick(object sender, EventArgs args)
        {
            try
            {
                using (OpenFileDialog dialog = new OpenFileDialog())
                {
                    dialog.Title = "اختيار ملف الترخيص";
                    dialog.Filter = "ملفات الترخيص (*.key;*.txt)|*.key;*.txt|كل الملفات (*.*)|*.*";
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                    string text = File.ReadAllText(dialog.FileName, Encoding.UTF8);
                    Theme.RunBusy(_btnImport, delegate
                    {
                        LicenseBLL.SetLicenseData(text); // verifies signature first; gates + audits
                        Theme.ShowInfo("تم استيراد الترخيص وتفعيله بنجاح.");
                    });
                    RefreshState();
                }
            }
            catch (BusinessException denied)
            {
                Theme.ShowError(denied.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmLicense import");
                Theme.ShowError("تعذّر استيراد الترخيص: " + unexpected.Message);
            }
        }
    }
}
