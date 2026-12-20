#if DEBUG
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// DEBUG-only automated visual test runner (launch with /uitest). For every
    /// previewable screen: opens it, runs the conservative GDI layout scan,
    /// captures a PNG, and (best-effort, time-boxed, MTA worker) inspects the
    /// live UIA tree through FlaUI. Writes VisualTests/uitest_report.md next to
    /// the executable. Never compiled into Release builds; FlaUI references are
    /// Debug-only in the csproj (see Docs/UI/VISUAL_TESTING.md).
    /// </summary>
    internal static class VisualTestRunner
    {
        public static void Run()
        {
            string outputDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VisualTests");
            Directory.CreateDirectory(outputDir);
            List<string> report = new List<string>();
            report.Add("# ModernTime Visual Test Report (DEBUG /uitest)");
            report.Add("");
            report.Add("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.Add("");
            int screens = 0;
            int screensWithIssues = 0;

            foreach (KeyValuePair<string, string> screen in FrmPreviewHost.ScreenList())
            {
                screens++;
                List<string> issues = new List<string>();
                Form form = null;
                try
                {
                    form = FrmPreviewHost.CreateForm(screen.Key);
                }
                catch (Exception createError)
                {
                    issues.Add("تعذر إنشاء النافذة: " + createError.Message);
                }
                if (form == null)
                {
                    report.Add("## " + screen.Value + " (" + screen.Key + ")");
                    report.Add("");
                    report.Add("- غير قابلة للمعاينة الآلية (تتطلب سياقًا حقيقيًا).");
                    report.Add("");
                    continue;
                }
                try
                {
                    form.Show();
                    Pump(600);
                    ScanTree(form, screen.Value, issues);
                    FlauiInspect(form, issues);
                    Capture(form, Path.Combine(outputDir, "screen_" + screen.Key + ".png"), issues);
                }
                catch (Exception screenError)
                {
                    issues.Add("فشل الفحص: " + screenError.Message);
                }
                finally
                {
                    if (form != null && !form.IsDisposed)
                    {
                        form.Close();
                    }
                    form = null;
                    Pump(200);
                }

                report.Add("## " + screen.Value + " (" + screen.Key + ")");
                report.Add("");
                if (issues.Count == 0)
                {
                    report.Add("- ✅ لا مشكلات في الفحص المحافظ + FlaUI.");
                }
                else
                {
                    screensWithIssues++;
                    foreach (string issue in issues)
                    {
                        report.Add("- ⚠️ " + issue);
                    }
                }
                report.Add("");
            }

            report.Add("---");
            report.Add("");
            report.Add("الإجمالي: " + screens + " شاشة، " + screensWithIssues + " بها ملاحظات.");
            string reportPath = Path.Combine(outputDir, "uitest_report.md");
            File.WriteAllLines(reportPath, report.ToArray());
            Theme.ShowInfo("انتهت الاختبارات البصرية.\nالتقرير: " + reportPath);
        }

        /// <summary>Pumps the message loop for the given duration so the shown
        /// form lays out and paints before inspection.</summary>
        private static void Pump(int milliseconds)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                Thread.Sleep(20);
            }
        }

        /// <summary>Conservative GDI scan (same rules as the studio diagnostics):
        /// visible controls outside their parent client area, zero-size controls.
        /// Overlap detection deliberately omitted (docked/RTL false positives).</summary>
        private static void ScanTree(Control root, string path, List<string> issues)
        {
            foreach (Control child in root.Controls)
            {
                if (!child.Visible)
                {
                    continue;
                }
                Rectangle parent = root.ClientRectangle;
                Rectangle bounds = child.Bounds;
                if (bounds.X < -1 || bounds.Y < -1 ||
                    bounds.Right > parent.Width + 1 || bounds.Bottom > parent.Height + 1)
                {
                    issues.Add("GDI: «" + Describe(child) + "» خارج حدود الحاوية تحت " + path +
                               ": " + bounds.ToString() + " ضمن " + parent.Width + "×" + parent.Height);
                }
                if (child.Width <= 0 || child.Height <= 0)
                {
                    issues.Add("GDI: «" + Describe(child) + "» بحجم صفري تحت " + path);
                }
                ScanTree(child, path + " ← " + Describe(child), issues);
            }
        }

        private static string Describe(Control control)
        {
            if (!string.IsNullOrEmpty(control.Name))
            {
                return control.Name;
            }
            if (!string.IsNullOrEmpty(control.Text))
            {
                return control.Text;
            }
            return control.GetType().Name;
        }

        /// <summary>FlaUI inspection on an MTA worker with a hard deadline:
        /// UIA client COM calls from the UI thread of the same process can
        /// deadlock on the message pump, so the UI thread pumps while the
        /// worker inspects; a timeout keeps the runner functional.</summary>
        private static void FlauiInspect(Form form, List<string> issues)
        {
            List<string> found = new List<string>();
            Thread worker = new Thread(delegate
            {
                try
                {
                    FlauiInspectCore(form, found);
                }
                catch (Exception flauiError)
                {
                    found.Add("FlaUI: استثناء — " + flauiError.Message);
                }
            });
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
            DateTime deadline = DateTime.UtcNow.AddSeconds(15);
            while (worker.IsAlive && DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                Thread.Sleep(50);
            }
            if (worker.IsAlive)
            {
                worker.Abort();
                worker.Join(300);
                found.Add("FlaUI: تجاوز المهلة (15 ثانية) — استُكمل بالفحص المحافظ فقط.");
            }
            issues.AddRange(found);
        }

        private static void FlauiInspectCore(Form form, List<string> found)
        {
            using (FlaUI.UIA3.UIA3Automation automation = new FlaUI.UIA3.UIA3Automation())
            {
                FlaUI.Core.Application app = FlaUI.Core.Application.Attach(
                    System.Diagnostics.Process.GetCurrentProcess().Id);
                FlaUI.Core.AutomationElements.Window window = app.GetMainWindow(automation);
                if (window == null)
                {
                    found.Add("FlaUI: لم تُعثر على نافذة رئيسية للعملية.");
                    return;
                }
                Rectangle windowBounds = window.BoundingRectangle;
                FlaUI.Core.AutomationElements.AutomationElement[] all = window.FindAllDescendants();
                int inspected = 0;
                foreach (FlaUI.Core.AutomationElements.AutomationElement element in all)
                {
                    inspected++;
                    if (inspected > 2000)
                    {
                        found.Add("FlaUI: تم فحص أول 2000 عنصر فقط من هذه الشاشة.");
                        break;
                    }
                    try
                    {
                        Rectangle bounds = element.BoundingRectangle;
                        string name = element.Name;
                        if (bounds.Width > 0 && bounds.Height > 0 && !windowBounds.Contains(bounds))
                        {
                            found.Add("FlaUI: عنصر خارج حدود النافذة «" + SafeName(name, element) +
                                      "» عند " + bounds.ToString());
                        }
                        if (element.ControlType == FlaUI.Core.Definitions.ControlType.Button &&
                            string.IsNullOrEmpty(name))
                        {
                            found.Add("FlaUI: زر بلا اسم (Name فارغ) عند " + bounds.ToString());
                        }
                    }
                    catch
                    {
                        // Some UIA elements refuse property reads — skip them.
                    }
                }
                found.Add("FlaUI: تم فحص " + inspected + " عنصر UIA على هذه الشاشة.");
            }
        }

        private static string SafeName(string name, FlaUI.Core.AutomationElements.AutomationElement element)
        {
            if (!string.IsNullOrEmpty(name))
            {
                return name;
            }
            try
            {
                return string.IsNullOrEmpty(element.ClassName) ? "?" : element.ClassName;
            }
            catch
            {
                return "?";
            }
        }

        /// <summary>Captures the live form via DrawToBitmap (mirrored RTL
        /// windows may capture mirrored content — same studio limitation).</summary>
        private static void Capture(Form form, string path, List<string> issues)
        {
            if (form.IsDisposed || form.Width < 1 || form.Height < 1)
            {
                return;
            }
            using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                bitmap.Save(path, ImageFormat.Png);
            }
        }
    }
}
#endif
