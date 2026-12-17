using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LicenseStudio
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            // A developer tool must NEVER fail silently: before this guard, any
            // exception during form construction or the message loop could close
            // the process with no visible feedback on machines where the Windows
            // Error Reporting dialog is suppressed ("double-click, nothing happens").
            // Every fatal path now shows an Arabic message box AND writes a crash
            // log (LicenseStudio-crash.log) next to the executable.
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                ReportFatal(e.Exception);
            };
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                ReportFatal(e.ExceptionObject as Exception);
            };
            try
            {
                Application.Run(new FrmMain());
            }
            catch (Exception ex)
            {
                ReportFatal(ex);
            }
        }

        /// <summary>Shows the full error to the developer and appends it to the
        /// crash log next to the executable (best effort - never throws).</summary>
        private static void ReportFatal(Exception ex)
        {
            try
            {
                string details = ex == null ? "(unknown)" : ex.ToString();
                TryWriteCrashLog(details);
                MessageBox.Show(
                    "تعذَّر تشغيل استوديو التراخيص.\n\n"
                    + details + "\n\n"
                    + "تم حفظ تفاصيل الخطأ في LicenseStudio-crash.log بجوار البرنامج.",
                    "استوديو التراخيص — خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception)
            {
            }
        }

        private static void TryWriteCrashLog(string details)
        {
            try
            {
                string path = null;
                try
                {
                    path = Path.Combine(
                        Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                        "LicenseStudio-crash.log");
                }
                catch (Exception)
                {
                }
                if (string.IsNullOrEmpty(path))
                {
                    path = "LicenseStudio-crash.log";
                }
                File.AppendAllText(
                    path,
                    "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + details + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch (Exception)
            {
            }
        }
    }
}
