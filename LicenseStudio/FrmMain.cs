using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LicenseStudio
{
    /// <summary>
    /// The standalone licence studio main screen: manage the companies the
    /// developer licenses, and for each company issue / renew / revoke
    /// signed subscription licences with different durations per company.
    /// Fully independent of the HR solution projects - only the licence
    /// FORMAT is shared with the application parser. The developer's RSA
    /// private key is read from a local file in memory only and its PATH
    /// (never its content) is remembered in LicenseStudio.xml.
    /// </summary>
    public class FrmMain : Form
    {
        private static readonly Color HeaderColor = Color.FromArgb(43, 87, 154);
        private static readonly Color GreenColor = Color.FromArgb(30, 120, 60);
        private static readonly Color RedColor = Color.FromArgb(160, 40, 40);
        private static readonly Color GrayColor = Color.FromArgb(110, 120, 140);

        private readonly string _storePath = CompanyStore.DefaultFilePath();
        private CompanyStore _store = new CompanyStore();
        private string _privateKeyXml;

        private readonly ListBox _lstCompanies = new ListBox();
        private readonly Label _lblCompanyName = new Label();
        private readonly Label _lblContact = new Label();
        private readonly Label _lblSubscription = new Label();
        private readonly Label _lblKeyStatus = new Label();
        private readonly DataGridView _grid = new DataGridView();
        private readonly StatusStrip _status = new StatusStrip();
        private SplitContainer _split;
        private readonly ToolStripStatusLabel _statusText = new ToolStripStatusLabel();

        public FrmMain()
        {
            Text = "Modern Time \u2014 \u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635 (\u0646\u0638\u0627\u0645 \u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643\u0627\u062a \u0627\u0644\u0645\u0633\u062a\u0642\u0644)";
            ClientSize = new Size(1100, 660);
            MinimumSize = new Size(900, 560);
            StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes;
            Font = new Font("Segoe UI", 9.75f);

            // ---- Header -------------------------------------------------
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 64;
            header.BackColor = HeaderColor;

            Label title = new Label();
            title.Text = "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635 \u2014 \u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643\u0627\u062a \u0644\u0643\u0644 \u0634\u0631\u0643\u0629 \u0648\u0644\u0645\u062f\u062f \u0645\u062e\u062a\u0644\u0641\u0629";
            title.ForeColor = Color.White;
            title.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            title.SetBounds(20, 8, 700, 30);

            _lblKeyStatus.ForeColor = Color.FromArgb(255, 230, 160);
            _lblKeyStatus.Font = new Font("Segoe UI", 9f);
            _lblKeyStatus.SetBounds(20, 38, 700, 20);

            Button btnKey = BuildToolbarButton("\u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635\u2026", 150);
            btnKey.SetBounds(920, 18, 150, 30);
            btnKey.Click += delegate { EnsurePrivateKey(); };

            header.Controls.Add(title);
            header.Controls.Add(_lblKeyStatus);
            header.Controls.Add(btnKey);

            // ---- Companies panel ----------------------------------------
            Panel companiesPanel = new Panel();
            companiesPanel.Dock = DockStyle.Fill;

            FlowLayoutPanel companiesToolbar = new FlowLayoutPanel();
            companiesToolbar.Dock = DockStyle.Top;
            companiesToolbar.Height = 40;
            companiesToolbar.FlowDirection = FlowDirection.RightToLeft;
            companiesToolbar.Padding = new Padding(6, 6, 6, 0);

            Button btnAddCompany = BuildToolbarButton("\u0634\u0631\u0643\u0629 \u062c\u062f\u064a\u062f\u0629", 110);
            btnAddCompany.Click += delegate { OnAddCompany(); };
            Button btnEditCompany = BuildToolbarButton("\u062a\u0639\u062f\u064a\u0644", 80);
            btnEditCompany.Click += delegate { OnEditCompany(); };
            Button btnDeleteCompany = BuildToolbarButton("\u062d\u0630\u0641", 80);
            btnDeleteCompany.Click += delegate { OnDeleteCompany(); };

            companiesToolbar.Controls.Add(btnAddCompany);
            companiesToolbar.Controls.Add(btnEditCompany);
            companiesToolbar.Controls.Add(btnDeleteCompany);

            _lstCompanies.Dock = DockStyle.Fill;
            _lstCompanies.IntegralHeight = false;
            _lstCompanies.Font = new Font("Segoe UI", 10f);
            _lstCompanies.SelectedIndexChanged += delegate { RefreshDetails(); };

            companiesPanel.Controls.Add(_lstCompanies);
            companiesPanel.Controls.Add(companiesToolbar);

            // ---- Details panel -------------------------------------------
            Panel detailsPanel = new Panel();
            detailsPanel.Dock = DockStyle.Fill;

            Label lblInfo = new Label();
            lblInfo.Dock = DockStyle.Top;
            lblInfo.Height = 76;
            lblInfo.Font = new Font("Segoe UI", 10f);
            lblInfo.Text = "";

            _lblCompanyName.SetBounds(0, 6, 740, 24);
            _lblCompanyName.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            _lblCompanyName.ForeColor = HeaderColor;
            _lblContact.SetBounds(0, 32, 740, 20);
            _lblContact.ForeColor = GrayColor;
            _lblSubscription.SetBounds(0, 54, 740, 20);
            _lblSubscription.Font = new Font("Segoe UI", 9.75f, FontStyle.Bold);
            lblInfo.Controls.Add(_lblCompanyName);
            lblInfo.Controls.Add(_lblContact);
            lblInfo.Controls.Add(_lblSubscription);

            FlowLayoutPanel actionsToolbar = new FlowLayoutPanel();
            actionsToolbar.Dock = DockStyle.Bottom;
            actionsToolbar.Height = 44;
            actionsToolbar.FlowDirection = FlowDirection.RightToLeft;
            actionsToolbar.Padding = new Padding(6, 6, 6, 0);

            Button btnIssue = BuildToolbarButton("\u0625\u0635\u062f\u0627\u0631 \u062a\u0631\u062e\u064a\u0635\u2026", 130);
            btnIssue.Click += delegate { IssueOrRenew(false); };
            Button btnRenew = BuildToolbarButton("\u062a\u062c\u062f\u064a\u062f\u2026", 110);
            btnRenew.Click += delegate { IssueOrRenew(true); };
            Button btnRevoke = BuildToolbarButton("\u0625\u0628\u0637\u0627\u0644 \u0627\u0644\u0646\u0634\u0637", 120);
            btnRevoke.Click += delegate { OnRevoke(); };
            Button btnCopy = BuildToolbarButton("\u0646\u0633\u062e \u0645\u0644\u0641 \u0622\u062e\u0631 \u062a\u0631\u062e\u064a\u0635", 150);
            btnCopy.Click += delegate { OnCopyLastFile(); };
            Button btnFolder = BuildToolbarButton("\u0641\u062a\u062d \u0645\u062c\u0644\u062f \u0627\u0644\u0645\u0644\u0641\u0627\u062a", 150);
            btnFolder.Click += delegate { OpenLicensesFolder(); };

            actionsToolbar.Controls.Add(btnIssue);
            actionsToolbar.Controls.Add(btnRenew);
            actionsToolbar.Controls.Add(btnRevoke);
            actionsToolbar.Controls.Add(btnCopy);
            actionsToolbar.Controls.Add(btnFolder);

            BuildGrid();
            _grid.Dock = DockStyle.Fill;

            detailsPanel.Controls.Add(_grid);
            detailsPanel.Controls.Add(actionsToolbar);
            detailsPanel.Controls.Add(lblInfo);

            _split = new SplitContainer();
            _split.Dock = DockStyle.Fill;
            // companies take ONE QUARTER of the width; the licences grid takes
            // the remaining three quarters (FixedPanel.None keeps the ratio on resize).
            // NOTE: the min sizes and the splitter distance are applied in OnFormLoad -
            // at constructor time the SplitContainer still has its default 150px width,
            // so Panel2MinSize = 400 would throw
            // "SplitterDistance must be between Panel1MinSize and Width - Panel2MinSize"
            // and the tool could never start.
            _split.Panel1.Controls.Add(companiesPanel);
            _split.Panel2.Controls.Add(detailsPanel);

            _status.Items.Add(_statusText);

            Controls.Add(_split);
            Controls.Add(header);
            Controls.Add(_status);
            MainMenuStrip = null;

            Load += delegate { ApplySplitterLayout(); OnFormLoad(); };
        }

        // ----------------------------------------------------------------
        // Initialization
        // ----------------------------------------------------------------

        /// <summary>Applies the quarter/three-quarters splitter layout AFTER the
        /// form is laid out: at constructor time the SplitContainer still has its
        /// default 150px width, so raising the panel min sizes there throws
        /// "SplitterDistance must be between Panel1MinSize and Width - Panel2MinSize".
        /// The order and the clamps below make the call safe at any real width.</summary>
        private void ApplySplitterLayout()
        {
            try
            {
                if (_split.Width < 400)
                {
                    PerformLayout(); // force the dock layout so _split carries its real width
                }
                int width = _split.Width > 0 ? _split.Width : ClientSize.Width;
                // target: companies = width / 4, clamped into the CURRENT legal range
                // (default min sizes 25/25); WinForms validates every setter against the
                // SplitterDistance, so order matters: distance first, then raise the min sizes
                int lo = _split.Panel1MinSize;
                int hi = Math.Max(lo, width - _split.Panel2MinSize);
                int distance = Math.Max(lo, Math.Min(width / 4, hi));
                _split.SplitterDistance = distance;
                _split.Panel1MinSize = Math.Min(200, Math.Max(lo, distance));
                _split.Panel2MinSize = Math.Min(400, Math.Max(_split.Panel2MinSize, width - distance - 10));
            }
            catch (Exception)
            {
                // layout preference only - never let it kill the tool
            }
        }

        private void OnFormLoad()
        {
            try
            {
                _store = CompanyStore.Load(_storePath);
            }
            catch (Exception)
            {
                _store = new CompanyStore();
                SetStatus("\u062a\u0639\u0630\u0651\u0631 \u0642\u0631\u0627\u0621\u0629 \u0645\u0644\u0641 \u0627\u0644\u0645\u062e\u0632\u0646 \u2014 \u062a\u0645 \u0627\u0644\u0628\u062f\u0621 \u0628\u0645\u062e\u0632\u0646 \u0641\u0627\u0631\u063a.", true);
            }
            // zero manual setup: create the store XML and the Licenses folder
            // on the very first run, and discover the private key automatically
            try
            {
                CompanyStore.EnsureStoreFile(_storePath);
            }
            catch (Exception)
            {
            }
            try
            {
                CompanyStore.LicensesFolder();
            }
            catch (Exception)
            {
            }
            AutoLoadPrivateKey();
            RefreshCompanies();
            RefreshKeyStatus();
        }

        /// <summary>Zero-manual-setup: silently loads the private key from the
        /// remembered path or the default license-private.xml beside the exe.
        /// The file dialog is only a LAST-RESORT fallback via EnsurePrivateKey.</summary>
        private void AutoLoadPrivateKey()
        {
            if (_privateKeyXml != null)
            {
                return;
            }
            string resolved = CompanyStore.ResolvePrivateKeyPath(_store.PrivateKeyPath);
            if (resolved == null)
            {
                return;
            }
            try
            {
                string xml = File.ReadAllText(resolved, Encoding.UTF8);
                if (!Signing.IsPrivateKey(xml))
                {
                    return;
                }
                _privateKeyXml = xml.Trim();
                _store.PrivateKeyPath = resolved;
                SaveStore();
            }
            catch (Exception)
            {
            }
        }

        private void RefreshKeyStatus()
        {
            if (_privateKeyXml != null)
            {
                _lblKeyStatus.Text = "\u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635: \u0645\u062d\u0645\u0644\u0641 \u0641\u064a \u0627\u0644\u0630\u0627\u0643\u0631\u0629 \u2714";
                return;
            }
            if (!string.IsNullOrEmpty(_store.PrivateKeyPath) && File.Exists(_store.PrivateKeyPath))
            {
                _lblKeyStatus.Text = "\u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635: \u0645\u0633\u062c\u0651\u0644 \u0627\u0644\u0645\u0633\u0627\u0631 (\u0633\u064a\u064f\u062d\u0645\u0651\u0644 \u0639\u0646\u062f \u0627\u0644\u0625\u0635\u062f\u0627\u0631) \u2014 " + _store.PrivateKeyPath;
            }
            else
            {
                _lblKeyStatus.Text = "\u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635: \u063a\u064a\u0631 \u0645\u062d\u062f\u0651\u062f \u2014 \u0627\u0636\u063a\u0637 \"\u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635\u2026\" \u0644\u0627\u062e\u062a\u064a\u0627\u0631 \u0645\u0644\u0641 license-private.xml";
            }
        }

        private void SetStatus(string message, bool isError)
        {
            _statusText.Text = message;
            _statusText.ForeColor = isError ? RedColor : GrayColor;
        }

        // ----------------------------------------------------------------
        // Private key management
        // ----------------------------------------------------------------

        /// <summary>Guarantees a loaded private key: cached in memory first,
        /// then the remembered path, then a file dialog. Returns false when
        /// the user cancelled or the chosen file is not a private key.</summary>
        private bool EnsurePrivateKey()
        {
            if (_privateKeyXml != null)
            {
                return true;
            }
            // automatic: remembered path, then the default beside the exe;
            // the dialog is only the last resort when nothing is found
            if (TryLoadKeyFrom(_store.PrivateKeyPath) || TryLoadKeyFrom(CompanyStore.DefaultPrivateKeyPath()))
            {
                return true;
            }
            return PickPrivateKey();
        }

        /// <summary>Silently loads and caches a private key from one path;
        /// remembers the path in the store on success, never throws.</summary>
        private bool TryLoadKeyFrom(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return false;
            }
            try
            {
                string xml = File.ReadAllText(path, Encoding.UTF8);
                if (!Signing.IsPrivateKey(xml))
                {
                    return false;
                }
                _privateKeyXml = xml.Trim();
                _store.PrivateKeyPath = path;
                SaveStore();
                RefreshKeyStatus();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private bool PickPrivateKey()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "\u0627\u062e\u062a\u0631 \u0645\u0644\u0641 \u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635 (license-private.xml)";
                dialog.Filter = "RSA key XML (*.xml)|*.xml|\u0643\u0644 \u0627\u0644\u0645\u0644\u0641\u0627\u062a (*.*)|*.*";
                dialog.InitialDirectory = AppDomain.CurrentDomain.BaseDirectory;
                dialog.FileName = "license-private.xml";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return false;
                }
                try
                {
                    string xml = File.ReadAllText(dialog.FileName, Encoding.UTF8);
                    string problem = Signing.DescribeKeyProblem(xml);
                    if (problem != null)
                    {
                        MessageBox.Show(this, problem
                                + "\n\n\u0627\u0644\u0645\u0644\u0641 \u0627\u0644\u0645\u062d\u062f\u062f: " + Path.GetFileName(dialog.FileName),
                            "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                    _privateKeyXml = xml.Trim();
                    _store.PrivateKeyPath = dialog.FileName;
                    SaveStore();
                    RefreshKeyStatus();
                    return true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "\u062a\u0639\u0630\u0651\u0631 \u0642\u0631\u0627\u0621\u0629 \u0627\u0644\u0645\u0644\u0641:\n" + ex.Message,
                        "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        // ----------------------------------------------------------------
        // Companies
        // ----------------------------------------------------------------

        private CompanyRecord SelectedCompany()
        {
            int index = _lstCompanies.SelectedIndex;
            if (index >= 0 && index < _store.Companies.Count)
            {
                return _store.Companies[index];
            }
            return null;
        }

        private void RefreshCompanies()
        {
            CompanyRecord selected = SelectedCompany();
            _lstCompanies.BeginUpdate();
            _lstCompanies.Items.Clear();
            for (int i = 0; i < _store.Companies.Count; i++)
            {
                _lstCompanies.Items.Add(CompanyListItem(_store.Companies[i]));
            }
            _lstCompanies.EndUpdate();
            if (_store.Companies.Count == 0)
            {
                RefreshDetails();
                return;
            }
            int target = selected != null ? _store.Companies.IndexOf(selected) : 0;
            _lstCompanies.SelectedIndex = target < 0 ? 0 : target;
        }

        /// <summary>Pure-ish: the list entry text \u2014 name + live subscription state.</summary>
        private static string CompanyListItem(CompanyRecord company)
        {
            string name = string.IsNullOrEmpty(company.Name) ? "(\u0628\u062f\u0648\u0646 \u0627\u0633\u0645)" : company.Name;
            LicenceRecord active = company.FindActive();
            if (active == null)
            {
                return name + "  \u2014  (\u0644\u0627 \u064a\u0648\u062c\u062f \u062a\u0631\u062e\u064a\u0635 \u0646\u0634\u0637)";
            }
            DateTime? expiresAt = active.GetExpiresAt();
            if (expiresAt == null)
            {
                return name + "  \u2014  (\u0646\u0634\u0637 \u2014 \u063a\u064a\u0631 \u0645\u062d\u062f\u0648\u062f)";
            }
            int? days = SubscriptionPlan.DaysRemaining(DateTime.Now.Date, expiresAt);
            if (days != null && days.Value < 0)
            {
                return name + "  \u2014  (\u0645\u0646\u062a\u0647\u064d \u0641\u064a " + active.ExpiresDate + ")";
            }
            return name + "  \u2014  (\u0646\u0634\u0637 \u2014 " + (days == null ? "?" : days.Value.ToString()) + " \u064a\u0648\u0645)";
        }

        private void OnAddCompany()
        {
            using (FrmCompanyDialog dialog = new FrmCompanyDialog("\u0634\u0631\u0643\u0629 \u062c\u062f\u064a\u062f\u0629", null, null, null))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                CompanyRecord company = new CompanyRecord();
                company.Id = Guid.NewGuid().ToString("N");
                company.Name = dialog.CompanyName;
                company.Contact = dialog.Contact;
                company.Notes = dialog.Notes;
                _store.Companies.Add(company);
                SaveStore();
                RefreshCompanies();
                _lstCompanies.SelectedIndex = _store.Companies.Count - 1;
            }
        }

        private void OnEditCompany()
        {
            CompanyRecord company = SelectedCompany();
            if (company == null)
            {
                MessageBox.Show(this, "\u0627\u062e\u062a\u0631 \u0634\u0631\u0643\u0629 \u0623\u0648\u0644\u064b\u0627.", "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (FrmCompanyDialog dialog = new FrmCompanyDialog("\u062a\u0639\u062f\u064a\u0644 \u0627\u0644\u0634\u0631\u0643\u0629", company.Name, company.Contact, company.Notes))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                company.Name = dialog.CompanyName;
                company.Contact = dialog.Contact;
                company.Notes = dialog.Notes;
                SaveStore();
                RefreshCompanies();
            }
        }

        private void OnDeleteCompany()
        {
            CompanyRecord company = SelectedCompany();
            if (company == null)
            {
                MessageBox.Show(this, "\u0627\u062e\u062a\u0631 \u0634\u0631\u0643\u0629 \u0623\u0648\u0644\u064b\u0627.", "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult confirm = MessageBox.Show(this,
                "\u062d\u0630\u0641 \u0627\u0644\u0634\u0631\u0643\u0629 \"" + company.Name + "\" \u0645\u0639 \u0643\u0644 \u0633\u062c\u0644\u0627\u062a \u062a\u0631\u0627\u062e\u064a\u0635\u0647\u0627\u061f\n(\u0645\u0644\u0641\u0627\u062a .key \u0627\u0644\u062a\u064a \u0633\u064f\u0644\u0651\u0645\u062a \u0645\u0633\u0628\u0642\u064b\u0627 \u062a\u0628\u0642\u0649 \u0635\u0627\u0644\u062d\u0629 \u062d\u062a\u0649 \u062a\u0627\u0631\u064a\u062e \u0627\u0646\u062a\u0647\u0627\u0626\u0647\u0627)",
                "\u062a\u0623\u0643\u064a\u062f \u0627\u0644\u062d\u0630\u0641", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes)
            {
                return;
            }
            _store.Companies.Remove(company);
            SaveStore();
            RefreshCompanies();
        }

        // ----------------------------------------------------------------
        // Details view
        // ----------------------------------------------------------------

        private void RefreshDetails()
        {
            _grid.Rows.Clear();
            CompanyRecord company = SelectedCompany();
            if (company == null)
            {
                _lblCompanyName.Text = "\u0644\u0627 \u064a\u0648\u062c\u062f \u0627\u062e\u062a\u064a\u0627\u0631";
                _lblContact.Text = "";
                _lblSubscription.Text = "";
                _lblSubscription.ForeColor = GrayColor;
                return;
            }
            _lblCompanyName.Text = company.Name;
            _lblContact.Text = string.IsNullOrEmpty(company.Contact) ? "" : "\u062a\u0648\u0627\u0635\u0644: " + company.Contact;
            LicenceRecord active = company.FindActive();
            if (active == null)
            {
                _lblSubscription.Text = "\u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643: \u0644\u0627 \u064a\u0648\u062c\u062f \u062a\u0631\u062e\u064a\u0635 \u0646\u0634\u0637";
                _lblSubscription.ForeColor = RedColor;
            }
            else
            {
                DateTime? expiresAt = active.GetExpiresAt();
                if (expiresAt == null)
                {
                    _lblSubscription.Text = "\u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643: " + active.PlanName + " \u2014 \u063a\u064a\u0631 \u0645\u062d\u062f\u0648\u062f";
                    _lblSubscription.ForeColor = GreenColor;
                }
                else
                {
                    int? days = SubscriptionPlan.DaysRemaining(DateTime.Now.Date, expiresAt);
                    string daysText = days == null ? "?" : days.Value.ToString();
                    if (days != null && days.Value < 0)
                    {
                        _lblSubscription.Text = "\u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643: " + active.PlanName + " \u2014 \u0627\u0646\u062a\u0647\u0649 \u0641\u064a "
                            + active.ExpiresDate + " (\u0645\u0646\u0630 " + Math.Abs(days.Value) + " \u064a\u0648\u0645)";
                        _lblSubscription.ForeColor = RedColor;
                    }
                    else
                    {
                        _lblSubscription.Text = "\u0627\u0644\u0627\u0634\u062a\u0631\u0627\u0643: " + active.PlanName + " \u2014 \u064a\u0646\u062a\u0647\u064a \u0641\u064a "
                            + active.ExpiresDate + " (\u0645\u062a\u0628\u0642\u064d " + daysText + " \u064a\u0648\u0645)";
                        _lblSubscription.ForeColor = days != null && days.Value <= 30 ? RedColor : GreenColor;
                    }
                }
            }
            // newest first
            for (int i = company.Licences.Count - 1; i >= 0; i--)
            {
                LicenceRecord record = company.Licences[i];
                bool expired = false;
                DateTime? expiresAt = record.GetExpiresAt();
                if (expiresAt != null)
                {
                    int? days = SubscriptionPlan.DaysRemaining(DateTime.Now.Date, expiresAt);
                    expired = days != null && days.Value < 0;
                }
                _grid.Rows.Add(
                    record.LicenseId,
                    record.PlanName,
                    record.IssuedDate,
                    string.IsNullOrEmpty(record.ExpiresDate) ? "\u063a\u064a\u0631 \u0645\u062d\u062f\u0648\u062f" : record.ExpiresDate,
                    record.StatusText() + (record.IsActive() && expired ? " (\u0645\u0646\u062a\u0647\u064d)" : ""),
                    record.MachineCode,
                    record.FileName,
                    record.Notes);
            }
        }

        private void BuildGrid()
        {
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.BackgroundColor = Color.White;
            _grid.BorderStyle = BorderStyle.None;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 241, 246);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(64, 80, 102);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            AddColumn("\u0631\u0642\u0645 \u0627\u0644\u062a\u0631\u062e\u064a\u0635", 150);
            AddColumn("\u0627\u0644\u062e\u0637\u0629", 110);
            AddColumn("\u062a\u0627\u0631\u064a\u062e \u0627\u0644\u0625\u0635\u062f\u0627\u0631", 100);
            AddColumn("\u062a\u0627\u0631\u064a\u062e \u0627\u0644\u0627\u0646\u062a\u0647\u0627\u0621", 100);
            AddColumn("\u0627\u0644\u062d\u0627\u0644\u0629", 90);
            AddColumn("\u0631\u0645\u0632 \u0627\u0644\u062c\u0647\u0627\u0632", 140);
            AddColumn("\u0627\u0644\u0645\u0644\u0641", 220);
            AddColumn("\u0645\u0644\u0627\u062d\u0638\u0627\u062a", 160);
        }

        private void AddColumn(string header, int width)
        {
            DataGridViewColumn column = new DataGridViewTextBoxColumn();
            column.HeaderText = header;
            column.MinimumWidth = Math.Min(60, width);
            column.FillWeight = width;
            _grid.Columns.Add(column);
        }

        // ----------------------------------------------------------------
        // Issue / renew
        // ----------------------------------------------------------------

        private void IssueOrRenew(bool isRenewal)
        {
            CompanyRecord company = SelectedCompany();
            if (company == null)
            {
                MessageBox.Show(this, "\u0627\u062e\u062a\u0631 \u0634\u0631\u0643\u0629 \u0623\u0648\u0644\u064b\u0627.", "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!EnsurePrivateKey())
            {
                return;
            }
            DateTime today = DateTime.Now.Date;
            LicenceRecord active = company.FindActive();
            DateTime baseDate = today;
            string previousPlanName = null;
            if (isRenewal)
            {
                if (active == null)
                {
                    MessageBox.Show(this, "\u0644\u0627 \u064a\u0648\u062c\u062f \u062a\u0631\u062e\u064a\u0635 \u0646\u0634\u0637 \u0644\u0644\u062a\u062c\u062f\u064a\u062f \u2014 \u0627\u0633\u062a\u062e\u062f\u0645 \"\u0625\u0635\u062f\u0627\u0631 \u062a\u0631\u062e\u064a\u0635\u2026\".",
                        "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                baseDate = SubscriptionPlan.RenewalBase(today, active.GetExpiresAt());
                previousPlanName = active.PlanName;
            }
            using (FrmIssueLicence dialog = new FrmIssueLicence(company.Name, baseDate, isRenewal, previousPlanName))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                try
                {
                    string licenseId = CompanyStore.NewLicenseId();
                    string payload = LicenceFile.BuildPayload(licenseId, company.Name, today,
                        dialog.PreviewExpiry, dialog.MachineCode, dialog.Notes);
                    string signature = Signing.Sign(_privateKeyXml, payload);
                    string fileText = LicenceFile.WrapFile(payload, signature);

                    // Self-check: the issued file must verify with the very key
                    // that signed it, otherwise nothing is recorded or delivered.
                    if (!LicenceFile.TryVerifyFile(fileText, _privateKeyXml))
                    {
                        MessageBox.Show(this, "\u0641\u0634\u0644 \u0627\u0644\u062a\u062d\u0642\u0642 \u0627\u0644\u0630\u0627\u062a\u064a \u0645\u0646 \u0627\u0644\u0645\u0644\u0641 \u0627\u0644\u0645\u0648\u0644\u0651\u0639 \u2014 \u0644\u0645 \u064a\u064f\u0633\u062c\u0651\u0644 \u0623\u064a \u062a\u0631\u062e\u064a\u0635. \u062a\u062d\u0642\u0642 \u0645\u0646 \u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635.",
                            "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    string fileName = CompanyStore.SafeFileName(company.Name, licenseId);
                    string filePath = Path.Combine(CompanyStore.LicensesFolder(), fileName);
                    File.WriteAllText(filePath, fileText, new UTF8Encoding(false));

                    LicenceRecord record = new LicenceRecord();
                    record.LicenseId = licenseId;
                    record.Licensee = company.Name;
                    record.PlanName = dialog.PlanName;
                    record.IssuedDate = LicenceFile.FormatDate(today);
                    record.ExpiresDate = LicenceFile.FormatDate(dialog.PreviewExpiry);
                    record.MachineCode = dialog.MachineCode;
                    record.Notes = dialog.Notes;
                    record.Status = LicenceRecord.StatusActive;
                    record.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    record.FileName = fileName;
                    company.Licences.Add(record);
                    CompanyStore.SupersedeActiveLicences(company, licenseId);
                    SaveStore();
                    RefreshCompanies();

                    MessageBox.Show(this,
                        "\u062a\u0645 \u0625\u0635\u062f\u0627\u0631 \u0648\u062a\u0648\u0642\u064a\u0639 \u0627\u0644\u062a\u0631\u062e\u064a\u0635 \u0628\u0646\u062c\u0627\u062d \u2714\n\n"
                        + "\u0631\u0642\u0645 \u0627\u0644\u062a\u0631\u062e\u064a\u0635: " + licenseId + "\n"
                        + "\u0627\u0644\u0634\u0631\u0643\u0629: " + company.Name + "\n"
                        + "\u0627\u0644\u062e\u0637\u0629: " + dialog.PlanName + "\n"
                        + "\u0627\u0644\u0627\u0646\u062a\u0647\u0627\u0621: " + (dialog.PreviewExpiry == null ? "\u063a\u064a\u0631 \u0645\u062d\u062f\u0648\u062f" : dialog.PreviewExpiry.Value.ToString("yyyy-MM-dd")) + "\n\n"
                        + "\u0627\u0644\u0645\u0644\u0641: " + filePath + "\n\n"
                        + "\u0633\u0644\u0651\u0645 \u0647\u0630\u0627 \u0627\u0644\u0645\u0644\u0641 \u0644\u0644\u0634\u0631\u0643\u0629 \u0644\u064a\u0636\u0639\u0647 \u0628\u0627\u0633\u0645 license.key \u0628\u062c\u0627\u0646\u0628 Modern Time.exe.",
                        "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "\u0641\u0634\u0644 \u0627\u0644\u0625\u0635\u062f\u0627\u0631:\n" + ex.Message,
                        "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // ----------------------------------------------------------------
        // Revoke / copy / folder
        // ----------------------------------------------------------------

        private void OnRevoke()
        {
            CompanyRecord company = SelectedCompany();
            if (company == null)
            {
                MessageBox.Show(this, "\u0627\u062e\u062a\u0631 \u0634\u0631\u0643\u0629 \u0623\u0648\u0644\u064b\u0627.", "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            LicenceRecord active = company.FindActive();
            if (active == null)
            {
                MessageBox.Show(this, "\u0644\u0627 \u064a\u0648\u062c\u062f \u062a\u0631\u062e\u064a\u0635 \u0646\u0634\u0637 \u0644\u0644\u0625\u0628\u0637\u0627\u0644.",
                    "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult confirm = MessageBox.Show(this,
                "\u0625\u0628\u0637\u0627\u0644 \u0627\u0644\u062a\u0631\u062e\u064a\u0635 \u0627\u0644\u0646\u0634\u0637 " + active.LicenseId + " \u0644\u0634\u0631\u0643\u0629 \"" + company.Name + "\"\u061f\n\n"
                + "\u0645\u0644\u0627\u062d\u0638\u0629: \u0627\u0644\u0645\u0644\u0641 \u0627\u0644\u0630\u064a \u062a\u0645 \u062a\u0633\u0644\u064a\u0645\u0647 \u0645\u0633\u0628\u0642\u064b\u0627 \u064a\u0628\u0642\u0649 \u0635\u0627\u0644\u062d\u064b\u0627 \u062a\u0642\u0646\u064a\u064b\u0627 \u062d\u062a\u0649 \u062a\u0627\u0631\u064a\u062e \u0627\u0646\u062a\u0647\u0627\u0626\u0647 \u2014\n"
                + "\u0627\u0644\u0625\u0628\u0637\u0627\u0644 \u0647\u0646\u0627 \u064a\u0633\u062c\u0651\u0644 \u0627\u0644\u062d\u0627\u0644\u0629 \u0641\u064a \u0627\u0644\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0644\u0644\u0645\u062a\u0627\u0628\u0639\u0629 \u0627\u0644\u0625\u062f\u0627\u0631\u064a\u0629.",
                "\u062a\u0623\u0643\u064a\u062f \u0627\u0644\u0625\u0628\u0637\u0627\u0644", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes)
            {
                return;
            }
            active.Status = LicenceRecord.StatusRevoked;
            SaveStore();
            RefreshCompanies();
            SetStatus("\u062a\u0645 \u0625\u0628\u0637\u0627\u0644 \u0627\u0644\u062a\u0631\u062e\u064a\u0635 " + active.LicenseId, false);
        }

        private void OnCopyLastFile()
        {
            CompanyRecord company = SelectedCompany();
            if (company == null || company.Licences.Count == 0)
            {
                MessageBox.Show(this, "\u0644\u0627 \u064a\u0648\u062c\u062f \u062a\u0631\u062e\u064a\u0635 \u0644\u0646\u0633\u062e \u0645\u0644\u0641\u0647.",
                    "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            LicenceRecord last = company.Licences[company.Licences.Count - 1];
            string path = Path.Combine(CompanyStore.LicensesFolder(), last.FileName ?? "");
            if (!File.Exists(path))
            {
                MessageBox.Show(this, "\u0645\u0644\u0641 \u0627\u0644\u062a\u0631\u062e\u064a\u0635 \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f \u0639\u0644\u0649 \u0627\u0644\u0642\u0631\u0635:\n" + path,
                    "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                Clipboard.SetText(File.ReadAllText(path, Encoding.UTF8));
                MessageBox.Show(this, "\u062a\u0645 \u0646\u0633\u062e \u0645\u062d\u062a\u0648\u0649 \u0645\u0644\u0641 \u0622\u062e\u0631 \u062a\u0631\u062e\u064a\u0635 \u0625\u0644\u0649 \u0627\u0644\u062d\u0627\u0641\u0638\u0629.\n"
                    + "\u0627\u0644\u0635\u0642\u0647 \u0641\u064a \u0645\u0644\u0641 \u0628\u0627\u0633\u0645 license.key \u0628\u062c\u0627\u0646\u0628 \u0628\u0631\u0646\u0627\u0645\u062c \u0627\u0644\u0634\u0631\u0643\u0629.",
                    "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "\u062a\u0639\u0630\u0651\u0631 \u0627\u0644\u0646\u0633\u062e:\n" + ex.Message,
                    "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenLicensesFolder()
        {
            try
            {
                System.Diagnostics.Process.Start(CompanyStore.LicensesFolder());
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "\u062a\u0639\u0630\u0651\u0631 \u0641\u062a\u062d \u0627\u0644\u0645\u062c\u0644\u062f:\n" + ex.Message,
                    "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveStore()
        {
            try
            {
                CompanyStore.Save(_store, _storePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "\u062a\u0639\u0630\u0651\u0631 \u062d\u0641\u0638 \u0627\u0644\u0645\u062e\u0632\u0646:\n" + ex.Message,
                    "\u0627\u0633\u062a\u0648\u062f\u064a\u0648 \u0627\u0644\u062a\u0631\u0627\u062e\u064a\u0635", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Button BuildToolbarButton(string text, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.Width = width;
            button.Height = 30;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Color.FromArgb(200, 208, 220);
            return button;
        }
    }
}
