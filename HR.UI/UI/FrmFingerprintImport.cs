using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// Excel/CVL fingerprint import screen (Phase 5). Flow: pick file → the
    /// BLL reads its columns and guesses a mapping → the user confirms the
    /// mapping and parses → a full preview (New/Duplicate/Unmapped/Invalid
    /// verdicts per row) → commit inserts only New rows. Every gate lives in
    /// FingerprintImportBLL (feature flag + Fingerprint.Import permission);
    /// this screen only renders results and never touches HR.DAL.
    /// </summary>
    public class FrmFingerprintImport : Form
    {
        private const string NoneItem = "(بدون)";

        private TextBox _txtFile;
        private Button _btnBrowse;
        private Button _btnParse;
        private ComboBox _cboEmployee;
        private ComboBox _cboDateTime;
        private ComboBox _cboDate;
        private ComboBox _cboTime;
        private ComboBox _cboDirection;
        private CheckBox _chkHeader;
        private DataGridView _grid;
        private Label _lblSummary;
        private Button _btnImport;
        private List<string> _columnLabels;

        public FrmFingerprintImport()
        {
            Theme.Apply(this, false);
            Text = "استيراد بصمات من ملف Excel";
            ClientSize = new Size(1050, 640);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;

            Panel header = new Panel();
            Label lblTitle = new Label();
            lblTitle.Text = "استيراد بصمات الحضور من ملفات Excel/CVL (CSV أو SpreadsheetML XML)";
            lblTitle.ForeColor = Theme.HeaderTextColor;
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            FlowLayoutPanel fileBar = new FlowLayoutPanel();
            fileBar.Dock = DockStyle.Top;
            fileBar.Height = 52;
            fileBar.BackColor = Theme.ToolbarColor;
            fileBar.FlowDirection = FlowDirection.LeftToRight;
            fileBar.WrapContents = false;
            fileBar.Padding = new Padding(6, 6, 6, 2);

            Label lblFile = new Label();
            lblFile.Text = "الملف:";
            lblFile.AutoSize = true;
            lblFile.Margin = new Padding(3, 9, 3, 0);

            _txtFile = new TextBox();
            _txtFile.ReadOnly = true;
            _txtFile.Width = 560;
            _txtFile.Margin = new Padding(1, 6, 1, 0);

            _btnBrowse = new Button();
            _btnBrowse.Text = "استعراض...";
            _btnBrowse.Margin = new Padding(8, 5, 3, 0);
            _btnBrowse.Click += delegate { Browse(); };
            Theme.StyleSecondaryButton(_btnBrowse);

            _btnParse = new Button();
            _btnParse.Text = "تحليل الملف";
            _btnParse.Margin = new Padding(8, 5, 3, 0);
            _btnParse.Click += delegate { ParseAndPreview(); };
            Theme.StyleSecondaryButton(_btnParse);

            fileBar.Controls.Add(lblFile);
            fileBar.Controls.Add(_txtFile);
            fileBar.Controls.Add(_btnBrowse);
            fileBar.Controls.Add(_btnParse);

            FlowLayoutPanel mapBar = new FlowLayoutPanel();
            mapBar.Dock = DockStyle.Top;
            mapBar.Height = 44;
            mapBar.BackColor = Theme.ToolbarColor;
            mapBar.FlowDirection = FlowDirection.LeftToRight;
            mapBar.WrapContents = false;
            mapBar.Padding = new Padding(6, 4, 6, 2);

            _cboEmployee = CreateMappingCombo(mapBar, "عمود الموظف:");
            _cboDateTime = CreateMappingCombo(mapBar, "التاريخ والوقت:");
            _cboDate = CreateMappingCombo(mapBar, "التاريخ:");
            _cboTime = CreateMappingCombo(mapBar, "الوقت:");
            _cboDirection = CreateMappingCombo(mapBar, "الاتجاه:");

            _chkHeader = new CheckBox();
            _chkHeader.Text = "السطر الأول رؤوس أعمدة";
            _chkHeader.AutoSize = true;
            _chkHeader.Margin = new Padding(12, 8, 3, 0);
            _chkHeader.CheckedChanged += delegate { if (_txtFile.Text.Length > 0) { ParseAndPreview(); } };
            mapBar.Controls.Add(_chkHeader);

            _grid = new DataGridView();
            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            FlowLayoutPanel bottomBar = new FlowLayoutPanel();
            bottomBar.Dock = DockStyle.Bottom;
            bottomBar.Height = 52;
            bottomBar.BackColor = Theme.ToolbarColor;
            bottomBar.FlowDirection = FlowDirection.LeftToRight;
            bottomBar.WrapContents = false;
            bottomBar.Padding = new Padding(6, 6, 6, 2);

            _lblSummary = new Label();
            _lblSummary.Text = "اختر ملفًا ثم اضغط «تحليل الملف».";
            _lblSummary.AutoSize = true;
            _lblSummary.ForeColor = Theme.BodyTextColor;
            _lblSummary.Margin = new Padding(3, 10, 3, 0);

            _btnImport = new Button();
            _btnImport.Text = "استيراد السجلات الجديدة";
            _btnImport.Margin = new Padding(18, 5, 3, 0);
            _btnImport.Enabled = false;
            _btnImport.Click += delegate { ImportNew(); };
            Theme.StyleSecondaryButton(_btnImport);

            Button btnClose = new Button();
            btnClose.Text = "إغلاق";
            btnClose.Margin = new Padding(8, 5, 3, 0);
            btnClose.Click += delegate { Close(); };
            Theme.StyleSecondaryButton(btnClose);

            bottomBar.Controls.Add(_lblSummary);
            bottomBar.Controls.Add(_btnImport);
            bottomBar.Controls.Add(btnClose);

            Controls.Add(_grid);
            Controls.Add(mapBar);
            Controls.Add(fileBar);
            Controls.Add(bottomBar);
            Controls.Add(header);
        }

        private ComboBox CreateMappingCombo(FlowLayoutPanel bar, string caption)
        {
            Label label = new Label();
            label.Text = caption;
            label.AutoSize = true;
            label.Margin = new Padding(10, 10, 3, 0);

            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Width = 130;
            combo.Margin = new Padding(1, 6, 1, 0);
            combo.Enabled = false;

            bar.Controls.Add(label);
            bar.Controls.Add(combo);
            return combo;
        }

        private void Browse()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "اختر ملف بصمات";
                dialog.Filter = "ملفات مدعومة (*.csv;*.txt;*.xml)|*.csv;*.txt;*.xml|كل الملفات (*.*)|*.*";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                _txtFile.Text = dialog.FileName;
            }
            LoadColumnsAndGuess();
            ParseAndPreview();
        }

        /// <summary>Reads the file's column labels and applies the header-based guess.</summary>
        private void LoadColumnsAndGuess()
        {
            try
            {
                bool hasHeaderRow;
                _columnLabels = FingerprintImportBLL.GetFileColumns(_txtFile.Text, out hasHeaderRow);
                _chkHeader.CheckedChanged -= ParseOnHeaderToggle;
                _chkHeader.Checked = hasHeaderRow;
                _chkHeader.CheckedChanged += ParseOnHeaderToggle;
                FillMappingCombo(_cboEmployee, _columnLabels);
                FillMappingCombo(_cboDateTime, _columnLabels);
                FillMappingCombo(_cboDate, _columnLabels);
                FillMappingCombo(_cboTime, _columnLabels);
                FillMappingCombo(_cboDirection, _columnLabels);
                ImportColumnMap guess = FingerprintImportBLL.GuessMap(_txtFile.Text);
                SelectColumn(_cboEmployee, guess.EmployeeColumn);
                SelectColumn(_cboDateTime, guess.DateTimeColumn);
                SelectColumn(_cboDate, guess.DateColumn);
                SelectColumn(_cboTime, guess.TimeColumn);
                SelectColumn(_cboDirection, guess.DirectionColumn);
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmFingerprintImport.LoadColumnsAndGuess");
                Theme.ShowError("حدث خطأ أثناء قراءة بنية الملف.");
            }
        }

        private void ParseOnHeaderToggle(object sender, EventArgs e)
        {
            ParseAndPreview();
        }

        private void ParseAndPreview()
        {
            try
            {
                if (_txtFile.Text.Length == 0)
                {
                    Theme.ShowInfo("اختر ملفًا أولًا.");
                    return;
                }
                ImportColumnMap map = ReadMapFromUi();
                ImportPreviewResult preview = null;
                Theme.RunBusy(_btnParse, delegate
                {
                    preview = FingerprintImportBLL.Preview(_txtFile.Text, map);
                    RenderPreview(preview);
                });
                _btnImport.Enabled = preview != null && preview.NewCount > 0;
            }
            catch (BusinessException expected)
            {
                _grid.Rows.Clear();
                _btnImport.Enabled = false;
                _lblSummary.Text = "";
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmFingerprintImport.ParseAndPreview");
                Theme.ShowError("حدث خطأ غير متوقع أثناء تحليل الملف — راجع السجلات.");
            }
        }

        private ImportColumnMap ReadMapFromUi()
        {
            ImportColumnMap map = new ImportColumnMap();
            map.EmployeeColumn = SelectedColumn(_cboEmployee);
            map.DateTimeColumn = SelectedColumn(_cboDateTime);
            map.DateColumn = SelectedColumn(_cboDate);
            map.TimeColumn = SelectedColumn(_cboTime);
            map.DirectionColumn = SelectedColumn(_cboDirection);
            map.HasHeaderRow = _chkHeader.Checked;
            return map;
        }

        private void RenderPreview(ImportPreviewResult preview)
        {
            _grid.Columns.Clear();
            _grid.Rows.Clear();
            AddColumn("Line", "السطر", 40);
            AddColumn("Status", "الحالة", 80);
            AddColumn("EmployeeCode", "كود الموظف", 70);
            AddColumn("EmployeeName", "الموظف", 150);
            AddColumn("RawEmployee", "رقم الملف", 70);
            AddColumn("Stamp", "التاريخ والوقت", 120);
            AddColumn("Direction", "الاتجاه", 55);
            AddColumn("Error", "ملاحظة", 200);

            foreach (FingerprintImportRow row in preview.Rows)
            {
                int rowIndex = _grid.Rows.Add();
                DataGridViewRow gridRow = _grid.Rows[rowIndex];
                gridRow.Cells["Line"].Value = row.LineNumber;
                gridRow.Cells["Status"].Value = TranslateStatus(row.Status);
                gridRow.Cells["RawEmployee"].Value = row.RawEmployee;
                gridRow.Cells["EmployeeCode"].Value = row.EmployeeCode ?? "-";
                gridRow.Cells["EmployeeName"].Value = row.EmployeeName ?? "-";
                gridRow.Cells["Stamp"].Value = row.LogTime == null ? row.RawStamp :
                    (object)row.LogTime.Value.ToString("yyyy-MM-dd HH:mm:ss");
                gridRow.Cells["Direction"].Value = TranslateDirection(row.InOutFlag);
                gridRow.Cells["Error"].Value = row.Error ?? "";

                Color? statusColor = StatusColor(row.Status);
                if (statusColor != null)
                {
                    gridRow.Cells["Status"].Style.BackColor = statusColor.Value;
                }
            }

            _lblSummary.Text = "الإجمالي: " + preview.TotalRows +
                " — جديد: " + preview.NewCount +
                " — مكرر (قاعدة البيانات): " + preview.DuplicateCount +
                " — مكرر (داخل الملف): " + preview.FileDuplicateCount +
                " — بلا موظف: " + preview.UnmappedCount +
                " — غير صالح: " + preview.InvalidCount +
                (preview.MinTime == null ? "" :
                    " — المدى: " + preview.MinTime.Value.ToString("yyyy-MM-dd HH:mm") +
                    " ← " + preview.MaxTime.Value.ToString("yyyy-MM-dd HH:mm"));
        }

        private void ImportNew()
        {
            try
            {
                ImportColumnMap map = ReadMapFromUi();
                ImportCommitResult result = null;
                Theme.RunBusy(_btnImport, delegate
                {
                    result = FingerprintImportBLL.Commit(_txtFile.Text, map);
                });
                Theme.ShowInfo("تم الاستيراد.\n\nأُدرج: " + result.Inserted +
                    "\nمكرر (تُرك كما هو): " + result.Duplicates +
                    "\nبلا موظف: " + result.Unmapped +
                    "\nغير صالح: " + result.Invalid +
                    "\n\nتم تسجيل العملية في سجل العمليات، وكل صف يحمل اسم ملف المصدر.");
                ParseAndPreview();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmFingerprintImport.ImportNew");
                Theme.ShowError("حدث خطأ غير متوقع أثناء الاستيراد — راجع السجلات.");
            }
        }

        private void FillMappingCombo(ComboBox combo, List<string> labels)
        {
            combo.Items.Clear();
            combo.Items.Add(NoneItem);
            foreach (string label in labels)
            {
                combo.Items.Add(label);
            }
            combo.SelectedIndex = 0;
            combo.Enabled = true;
        }

        private static void SelectColumn(ComboBox combo, int columnIndex)
        {
            int itemIndex = columnIndex + 1;
            if (itemIndex >= 0 && itemIndex < combo.Items.Count)
            {
                combo.SelectedIndex = itemIndex;
            }
        }

        private static int SelectedColumn(ComboBox combo)
        {
            return combo.SelectedIndex <= 0 ? -1 : combo.SelectedIndex - 1;
        }

        private static string TranslateStatus(string status)
        {
            if (status == FingerprintImportBLL.StatusNew) return "جديد";
            if (status == FingerprintImportBLL.StatusDuplicate) return "مكرر";
            if (status == FingerprintImportBLL.StatusFileDuplicate) return "مكرر بالملف";
            if (status == FingerprintImportBLL.StatusUnmapped) return "بلا موظف";
            if (status == FingerprintImportBLL.StatusInvalid) return "غير صالح";
            return status ?? "-";
        }

        private static string TranslateDirection(int? flag)
        {
            if (flag == null) return "-";
            if (flag.Value == 0) return "دخول";
            if (flag.Value == 1) return "خروج";
            return flag.Value.ToString();
        }

        private static Color? StatusColor(string status)
        {
            if (status == FingerprintImportBLL.StatusNew) return Theme.StatusOk;
            if (status == FingerprintImportBLL.StatusDuplicate) return Theme.StatusWarn;
            if (status == FingerprintImportBLL.StatusFileDuplicate) return Theme.StatusWarn;
            if (status == FingerprintImportBLL.StatusUnmapped) return Theme.StatusBad;
            if (status == FingerprintImportBLL.StatusInvalid) return Theme.StatusBad;
            return null;
        }

        private void AddColumn(string name, string header, int fillWeight)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.Name = name;
            column.HeaderText = header;
            column.FillWeight = fillWeight;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            _grid.Columns.Add(column);
        }
    }
}
