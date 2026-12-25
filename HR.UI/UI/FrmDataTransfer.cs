using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HR.BLL;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.UI.UI
{
    /// <summary>
    /// M5 admin tool: explicit, permission-gated transfer of the rows of an
    /// Access MDB into the active, already-initialized PostgreSQL database.
    /// The safety contract lives in DataTransferBLL (PreTransfer backup,
    /// non-empty-target refusal, per-table transactions, count verification,
    /// identity re-synchronisation) — this form only collects the source path,
    /// streams the progress log and shows the Arabic report.
    /// </summary>
    internal class FrmDataTransfer : Form
    {
        private TextBox _txtSource;
        private TextBox _txtLog;
        private Button _btnTransfer;

        public FrmDataTransfer()
        {
            Theme.Apply(this);
            Text = "نقل البيانات من Access إلى PostgreSQL";
            ClientSize = new Size(640, 480);
            Theme.ApplyMinimumSize(this);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;

            Panel header = new Panel();
            header.Height = 44;
            Label lblTitle = new Label();
            lblTitle.Text = "أداة نقل البيانات من قاعدة Access إلى قاعدة PostgreSQL";
            lblTitle.Font = Theme.Font(12f);
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            Theme.StyleHeader(header);
            header.Controls.Add(lblTitle);
            header.Dock = DockStyle.Top;

            Label lblSource = new Label();
            lblSource.Text = "ملف قاعدة بيانات Access المصدر (MDB):";
            lblSource.Location = new Point(20, 56);
            lblSource.Size = new Size(600, 22);
            lblSource.TextAlign = ContentAlignment.MiddleLeft;

            _txtSource = new TextBox();
            _txtSource.Location = new Point(20, 80);
            _txtSource.Size = new Size(500, 26);
            _txtSource.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _txtSource.Text = File.Exists(AppContext.DatabasePath) ? AppContext.DatabasePath : string.Empty;

            Button btnBrowse = new Button();
            btnBrowse.Text = "استعراض";
            btnBrowse.Location = new Point(532, 78);
            btnBrowse.Size = new Size(88, 30);
            btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowse.Click += delegate { OnBrowseClick(); };
            Theme.StyleSecondaryButton(btnBrowse);

            Label lblNotes = new Label();
            lblNotes.Text = "قواعد النقل:\n"
                + "• يجب أن يكون النظام مفعّلًا على محرك PostgreSQL وقاعدة البيانات مهيأة.\n"
                + "• يُرفض النقل إذا وُجد أي جدول هدف غير فارغ — لا مزج بيانات ولا تدمير صامت.\n"
                + "• تُنشأ نسخة أمان (PreTransfer) من الملف المصدر قبل البدء إجباريًا.\n"
                + "• كل جدول يُنقل داخل معاملة واحدة مع التحقق من تطابق الأعداد ومزامنة الترقيم.";
            lblNotes.Location = new Point(20, 116);
            lblNotes.Size = new Size(600, 76);
            lblNotes.ForeColor = Theme.StatusWarn;

            _txtLog = new TextBox();
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.Location = new Point(20, 200);
            _txtLog.Size = new Size(600, 220);
            _txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            _btnTransfer = new Button();
            _btnTransfer.Text = "بدء النقل";
            _btnTransfer.Location = new Point(20, 432);
            _btnTransfer.Size = new Size(150, 34);
            _btnTransfer.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnTransfer.Click += delegate { Theme.RunBusy(_btnTransfer, OnTransferClick); };
            Theme.StylePrimaryButton(_btnTransfer);

            Button btnClose = new Button();
            btnClose.Text = "إغلاق";
            btnClose.Location = new Point(556, 432);
            btnClose.Size = new Size(64, 34);
            btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnClose.DialogResult = DialogResult.Cancel;
            btnClose.Click += delegate { Close(); };
            Theme.StyleSecondaryButton(btnClose);

            Controls.Add(header);
            Controls.Add(lblSource);
            Controls.Add(_txtSource);
            Controls.Add(btnBrowse);
            Controls.Add(lblNotes);
            Controls.Add(_txtLog);
            Controls.Add(_btnTransfer);
            Controls.Add(btnClose);
            CancelButton = btnClose;
        }

        private void OnBrowseClick()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "قاعدة بيانات Access (*.mdb)|*.mdb";
                dialog.Title = "اختيار ملف قاعدة البيانات المصدر";
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _txtSource.Text = dialog.FileName;
                }
            }
        }

        private void OnTransferClick()
        {
            if (!Theme.Confirm("سيتم نقل بيانات الجداول من ملف Access المصدر إلى قاعدة PostgreSQL المفعّلة.\n"
                + "لن يتم حذف أي بيانات من المصدر، ولن يتم النقل إذا وُجد أي جدول هدف غير فارغ.\n"
                + "أغلق شاشات الكتابة على الأجهزة الأخرى قبل المتابعة. هل تريد البدء؟"))
            {
                return;
            }
            _txtLog.Clear();
            Log("بدء النقل ...");
            try
            {
                DataTransferReport report = DataTransferBLL.TransferAccessToPostgreSql(_txtSource.Text.Trim(),
                    delegate(string message) { Log(message); });
                Log(report.SummaryText());
                if (report.Success)
                {
                    Theme.ShowInfo("اكتمل نقل البيانات بنجاح.\n" + report.SummaryText());
                }
                else
                {
                    Theme.ShowError("لم يكتمل النقل — راجع التقرير.\n" + report.SummaryText());
                }
            }
            catch (System.Security.SecurityException permission)
            {
                Theme.ShowError(permission.Message);
            }
            catch (BusinessException business)
            {
                Log(business.Message);
                Theme.ShowError(business.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmDataTransfer.OnTransferClick");
                Theme.ShowError("حدث خطأ غير متوقع أثناء النقل — راجع السجل.");
            }
        }

        private void Log(string message)
        {
            _txtLog.AppendText(message + Environment.NewLine);
        }
    }
}
