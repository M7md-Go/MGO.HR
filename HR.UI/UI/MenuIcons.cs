using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace HR.UI.UI
{
    /// <summary>
    /// Procedural 16x16 menu icons for every program function, drawn with GDI+
    /// at first use and cached (no external image assets, per project rule 4).
    /// Unknown ids fall back to a neutral generic glyph.
    /// </summary>
    public static class MenuIcons
    {
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();
        private static readonly object Gate = new object();
        private static readonly Color Ink = Color.FromArgb(64, 80, 102);
        private static readonly Color Accent = Color.FromArgb(43, 87, 154);

        /// <summary>Returns the cached icon for a module id; never throws.</summary>
        public static Bitmap For(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    return Generic();
                }
                lock (Gate)
                {
                    Bitmap existing;
                    if (Cache.TryGetValue(id, out existing))
                    {
                        return existing;
                    }
                    Bitmap icon = Draw(id);
                    Cache[id] = icon;
                    return icon;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Bitmap Draw(string id)
        {
            Bitmap bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(Ink, 1.5f))
                using (Pen a = new Pen(Accent, 1.5f))
                {
                    switch (id)
                    {
                        case "dashboard": Grid(g, p); break;
                        case "alerts": Bell(g, p); break;
                        case "backup": Floppy(g, p); break;
                        case "users": Users(g, p); break;
                        case "roles": Shield(g, a); break;
                        case "settings": Gear(g, p); break;
                        case "printsettings": Printer(g, p); break;
                        case "logins": DoorArrow(g, p); break;
                        case "audit": Document(g, p); break;
                        case "changepassword": Key(g, p); break;
                        case "logout": Logout(g, p); break;
                        case "exit": Exit(g, p); break;
                        case "employees": Person(g, p); break;
                        case "archive": Box(g, p); break;
                        case "org": OrgChart(g, p); break;
                        case "shifts": Clock(g, p); break;
                        case "emphistory": History(g, p); break;
                        case "leaves": Sun(g, a); break;
                        case "longleaves": CalendarMoon(g, p); break;
                        case "missions": Briefcase(g, p); break;
                        case "penalties": Warning(g, a); break;
                        case "leavetypes": Tag(g, p); break;
                        case "longleavetypes": ListLines(g, p); break;
                        case "balanceentry": PlusSquare(g, p); break;
                        case "monthly": Calendar(g, p); break;
                        case "empschedule": CalendarPerson(g, p); break;
                        case "schedchanges": Swap(g, p); break;
                        case "attengine": Engine(g, p); break;
                        case "devices": Fingerprint(g, p); break;
                        case "fplogs": FingerprintLines(g, p); break;
                        case "holidays": Star(g, a); break;
                        case "overtime": ClockPlus(g, p); break;
                        case "adjustments": Pencil(g, p); break;
                        case "attexceptions": Exclaim(g, a); break;
                        case "reports": Chart(g, p); break;
                        case "dbinfo": DatabaseInfo(g, p); break;
                        case "dbtables": Table(g, p); break;
                        case "dbcleanup": Eraser(g, p); break;
                        case "demo": Wand(g, p); break;
                        case "about": Info(g, p); break;
                        case "developer": Code(g, p); break;
                        case "monthlocks": LockGlyph(g, p); break;
                        case "license": Certificate(g, p); break;
                        case "licensemanager": Key(g, p); break;
                        default: Generic(g, p); break;
                    }
                }
            }
            return bmp;
        }

        // ---------------- glyph builders (16x16 canvas) ----------------

        private static void Grid(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 1.5f, 1.5f, 5f, 5f);
            g.DrawRectangle(p, 9.5f, 1.5f, 5f, 5f);
            g.DrawRectangle(p, 1.5f, 9.5f, 5f, 5f);
            g.DrawRectangle(p, 9.5f, 9.5f, 5f, 5f);
        }

        private static void Bell(Graphics g, Pen p)
        {
            g.DrawArc(p, 4f, 2f, 8f, 9f, 180f, 180f);
            g.DrawLine(p, 3f, 11f, 13f, 11f);
            g.DrawEllipse(p, 7f, 12f, 2f, 2f);
        }

        private static void Floppy(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 2f, 2f, 12f, 12f);
            g.DrawRectangle(p, 5f, 2f, 5f, 4f);
            g.DrawRectangle(p, 4f, 9f, 8f, 5f);
        }

        private static void Users(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 1.5f, 2f, 5f, 5f);
            g.DrawArc(p, 0.5f, 8f, 7f, 8f, 180f, 180f);
            g.DrawEllipse(p, 9f, 3.5f, 4f, 4f);
            g.DrawArc(p, 8.5f, 8.5f, 5.5f, 7f, 180f, 180f);
        }

        private static void Shield(Graphics g, Pen p)
        {
            PointF[] points = new PointF[]
            {
                new PointF(8f, 1.5f), new PointF(13.5f, 3.5f), new PointF(13.5f, 8f),
                new PointF(11f, 12.5f), new PointF(8f, 14.5f), new PointF(5f, 12.5f),
                new PointF(2.5f, 8f), new PointF(2.5f, 3.5f)
            };
            g.DrawPolygon(p, points);
            g.DrawLine(p, 5.5f, 8f, 7.5f, 10f);
            g.DrawLine(p, 7.5f, 10f, 11f, 5.5f);
        }

        private static void Gear(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 5f, 5f, 6f, 6f);
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4.0;
                float x1 = 8f + (float)Math.Cos(angle) * 3.5f;
                float y1 = 8f + (float)Math.Sin(angle) * 3.5f;
                float x2 = 8f + (float)Math.Cos(angle) * 5.8f;
                float y2 = 8f + (float)Math.Sin(angle) * 5.8f;
                g.DrawLine(p, x1, y1, x2, y2);
            }
        }

        private static void Printer(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 5f, 1.5f, 6f, 4f);
            g.DrawRectangle(p, 2.5f, 6f, 11f, 5f);
            g.DrawRectangle(p, 5f, 11f, 6f, 3.5f);
        }

        private static void DoorArrow(Graphics g, Pen p)
        {
            g.DrawLine(p, 10.5f, 2f, 13.5f, 2f);
            g.DrawLine(p, 13.5f, 2f, 13.5f, 14f);
            g.DrawLine(p, 10.5f, 14f, 13.5f, 14f);
            g.DrawLine(p, 2f, 8f, 11f, 8f);
            g.DrawLine(p, 8f, 5f, 11f, 8f);
            g.DrawLine(p, 8f, 11f, 11f, 8f);
        }

        private static void Document(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 3.5f, 1.5f, 9f, 13f);
            g.DrawLine(p, 5.5f, 4.5f, 10.5f, 4.5f);
            g.DrawLine(p, 5.5f, 7.5f, 10.5f, 7.5f);
            g.DrawLine(p, 5.5f, 10.5f, 9f, 10.5f);
        }

        private static void Key(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 1.5f, 5.5f, 5f, 5f);
            g.DrawLine(p, 6.5f, 8f, 14f, 8f);
            g.DrawLine(p, 11.5f, 8f, 11.5f, 11f);
            g.DrawLine(p, 14f, 8f, 14f, 10.5f);
        }

        private static void Logout(Graphics g, Pen p)
        {
            g.DrawLine(p, 11f, 2f, 14f, 2f);
            g.DrawLine(p, 14f, 2f, 14f, 14f);
            g.DrawLine(p, 11f, 14f, 14f, 14f);
            g.DrawLine(p, 1.5f, 8f, 10f, 8f);
            g.DrawLine(p, 7f, 5f, 10f, 8f);
            g.DrawLine(p, 7f, 11f, 10f, 8f);
        }

        private static void Exit(Graphics g, Pen p)
        {
            g.DrawLine(p, 6f, 2f, 2f, 2f);
            g.DrawLine(p, 2f, 2f, 2f, 14f);
            g.DrawLine(p, 2f, 14f, 6f, 14f);
            g.DrawLine(p, 6f, 8f, 14f, 8f);
            g.DrawLine(p, 11f, 5f, 14f, 8f);
            g.DrawLine(p, 11f, 11f, 14f, 8f);
        }

        private static void Person(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 5f, 1.5f, 6f, 6f);
            g.DrawArc(p, 2.5f, 8.5f, 11f, 9f, 180f, 180f);
        }

        private static void Box(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 1.5f, 3f, 13f, 4f);
            g.DrawRectangle(p, 3f, 7f, 10f, 7f);
            g.DrawRectangle(p, 6.5f, 9.5f, 3f, 2f);
        }

        private static void OrgChart(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 6f, 1.5f, 4f, 3.5f);
            g.DrawRectangle(p, 1.5f, 11f, 4f, 3.5f);
            g.DrawRectangle(p, 10.5f, 11f, 4f, 3.5f);
            g.DrawLine(p, 8f, 5f, 8f, 8f);
            g.DrawLine(p, 3.5f, 8f, 12.5f, 8f);
            g.DrawLine(p, 3.5f, 8f, 3.5f, 11f);
            g.DrawLine(p, 12.5f, 8f, 12.5f, 11f);
        }

        private static void Clock(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 1.5f, 1.5f, 13f, 13f);
            g.DrawLine(p, 8f, 8f, 8f, 4.5f);
            g.DrawLine(p, 8f, 8f, 11f, 9.5f);
        }

        private static void History(Graphics g, Pen p)
        {
            g.DrawArc(p, 2.5f, 2.5f, 12f, 12f, 120f, 300f);
            g.DrawLine(p, 8f, 8f, 8f, 5f);
            g.DrawLine(p, 8f, 8f, 10.5f, 9.5f);
            g.DrawLine(p, 2.5f, 2.5f, 2.5f, 5.5f);
            g.DrawLine(p, 2.5f, 2.5f, 5.5f, 2.5f);
        }

        private static void Sun(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 5f, 5f, 6f, 6f);
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4.0;
                g.DrawLine(p,
                    8f + (float)Math.Cos(angle) * 4f,
                    8f + (float)Math.Sin(angle) * 4f,
                    8f + (float)Math.Cos(angle) * 6.2f,
                    8f + (float)Math.Sin(angle) * 6.2f);
            }
        }

        private static void CalendarMoon(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 1.5f, 3f, 13f, 11.5f);
            g.DrawLine(p, 1.5f, 6f, 14.5f, 6f);
            g.DrawLine(p, 4.5f, 1.5f, 4.5f, 4f);
            g.DrawLine(p, 11.5f, 1.5f, 11.5f, 4f);
            g.DrawArc(p, 7f, 8.5f, 5f, 4.5f, 90f, 180f);
        }

        private static void Briefcase(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 1.5f, 5.5f, 13f, 8f);
            g.DrawArc(p, 5.5f, 2f, 5f, 6f, 180f, 180f);
            g.DrawLine(p, 1.5f, 9.5f, 14.5f, 9.5f);
        }

        private static void Warning(Graphics g, Pen p)
        {
            PointF[] points = new PointF[]
            {
                new PointF(8f, 1.5f), new PointF(14.5f, 13.5f), new PointF(1.5f, 13.5f)
            };
            g.DrawPolygon(p, points);
            g.DrawLine(p, 8f, 5.5f, 8f, 9.5f);
            g.DrawLine(p, 8f, 11.2f, 8f, 11.3f);
        }

        private static void Tag(Graphics g, Pen p)
        {
            PointF[] points = new PointF[]
            {
                new PointF(2f, 2f), new PointF(8f, 2f), new PointF(14f, 8f),
                new PointF(8f, 14f), new PointF(2f, 8f)
            };
            g.DrawPolygon(p, points);
            g.DrawEllipse(p, 4f, 4f, 2.5f, 2.5f);
        }

        private static void ListLines(Graphics g, Pen p)
        {
            g.DrawLine(p, 2f, 4f, 3f, 4f);
            g.DrawLine(p, 2f, 8f, 3f, 8f);
            g.DrawLine(p, 2f, 12f, 3f, 12f);
            g.DrawLine(p, 5f, 4f, 14f, 4f);
            g.DrawLine(p, 5f, 8f, 14f, 8f);
            g.DrawLine(p, 5f, 12f, 12f, 12f);
        }

        private static void PlusSquare(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 1.5f, 1.5f, 13f, 13f);
            g.DrawLine(p, 8f, 4.5f, 8f, 11.5f);
            g.DrawLine(p, 4.5f, 8f, 11.5f, 8f);
        }

        private static void Calendar(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 1.5f, 3f, 13f, 11.5f);
            g.DrawLine(p, 1.5f, 6f, 14.5f, 6f);
            g.DrawLine(p, 4.5f, 1.5f, 4.5f, 4f);
            g.DrawLine(p, 11.5f, 1.5f, 11.5f, 4f);
            g.DrawLine(p, 8f, 6f, 8f, 14.5f);
            g.DrawLine(p, 1.5f, 10f, 14.5f, 10f);
        }

        private static void CalendarPerson(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 1.5f, 3f, 13f, 11.5f);
            g.DrawLine(p, 1.5f, 6f, 14.5f, 6f);
            g.DrawLine(p, 4.5f, 1.5f, 4.5f, 4f);
            g.DrawLine(p, 11.5f, 1.5f, 11.5f, 4f);
            g.DrawEllipse(p, 6f, 8f, 3f, 3f);
            g.DrawArc(p, 5f, 11f, 5f, 4f, 180f, 180f);
        }

        private static void Swap(Graphics g, Pen p)
        {
            g.DrawLine(p, 2f, 5f, 13f, 5f);
            g.DrawLine(p, 10.5f, 2.5f, 13f, 5f);
            g.DrawLine(p, 10.5f, 7.5f, 13f, 5f);
            g.DrawLine(p, 14f, 11f, 3f, 11f);
            g.DrawLine(p, 5.5f, 8.5f, 3f, 11f);
            g.DrawLine(p, 5.5f, 13.5f, 3f, 11f);
        }

        private static void Engine(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 2f, 2f, 12f, 12f);
            PointF[] bolt = new PointF[]
            {
                new PointF(8.5f, 4f), new PointF(5.5f, 8.5f), new PointF(7.5f, 8.5f),
                new PointF(6.8f, 12f), new PointF(10.5f, 7.2f), new PointF(8.4f, 7.2f)
            };
            g.DrawPolygon(p, bolt);
        }

        private static void Fingerprint(Graphics g, Pen p)
        {
            g.DrawArc(p, 4f, 3f, 8f, 10f, 150f, 240f);
            g.DrawArc(p, 5.5f, 5.5f, 5f, 7f, 170f, 200f);
            g.DrawLine(p, 8f, 9.5f, 8f, 12.5f);
            g.DrawArc(p, 2.5f, 4.5f, 11f, 9f, 180f, 150f);
        }

        private static void FingerprintLines(Graphics g, Pen p)
        {
            g.DrawArc(p, 1.5f, 2.5f, 7f, 9f, 90f, 220f);
            g.DrawArc(p, 2.5f, 5f, 4.5f, 5f, 100f, 200f);
            g.DrawLine(p, 10.5f, 4f, 14.5f, 4f);
            g.DrawLine(p, 10.5f, 8f, 14.5f, 8f);
            g.DrawLine(p, 10.5f, 12f, 13.5f, 12f);
        }

        private static void Star(Graphics g, Pen p)
        {
            PointF[] points = new PointF[]
            {
                new PointF(8f, 1.5f), new PointF(9.8f, 5.8f), new PointF(14.5f, 6.1f),
                new PointF(10.9f, 9.1f), new PointF(12.1f, 13.7f), new PointF(8f, 11.2f),
                new PointF(3.9f, 13.7f), new PointF(5.1f, 9.1f), new PointF(1.5f, 6.1f),
                new PointF(6.2f, 5.8f)
            };
            g.DrawPolygon(p, points);
        }

        private static void ClockPlus(Graphics g, Pen p)
        {
            g.DrawArc(p, 1.5f, 1.5f, 10f, 10f, 0f, 360f);
            g.DrawLine(p, 6.5f, 6.5f, 6.5f, 3.5f);
            g.DrawLine(p, 6.5f, 6.5f, 9f, 7.5f);
            g.DrawLine(p, 11f, 12f, 15f, 12f);
            g.DrawLine(p, 13f, 10f, 13f, 14f);
        }

        private static void Pencil(Graphics g, Pen p)
        {
            PointF[] body = new PointF[]
            {
                new PointF(11.5f, 1.8f), new PointF(14.2f, 4.5f), new PointF(5.5f, 13.2f),
                new PointF(2.8f, 10.5f)
            };
            g.DrawPolygon(p, body);
            g.DrawLine(p, 9.7f, 3.6f, 12.4f, 6.3f);
        }

        private static void Exclaim(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 1.5f, 1.5f, 13f, 13f);
            g.DrawLine(p, 8f, 4.5f, 8f, 9f);
            g.DrawLine(p, 8f, 10.8f, 8f, 10.9f);
        }

        private static void Chart(Graphics g, Pen p)
        {
            g.DrawLine(p, 2f, 1.5f, 2f, 14f);
            g.DrawLine(p, 2f, 14f, 14.5f, 14f);
            g.DrawRectangle(p, 4f, 8f, 2.5f, 4f);
            g.DrawRectangle(p, 8f, 5f, 2.5f, 7f);
            g.DrawRectangle(p, 12f, 3f, 2.5f, 9f);
        }

        private static void DatabaseInfo(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 2f, 2f, 7f, 3f);
            g.DrawLine(p, 2f, 3.5f, 2f, 9f);
            g.DrawLine(p, 9f, 3.5f, 9f, 9f);
            g.DrawArc(p, 2f, 7.5f, 7f, 3f, 0f, 180f);
            g.DrawEllipse(p, 9.5f, 7.5f, 5f, 5f);
            g.DrawLine(p, 12f, 9.5f, 12f, 9.6f);
            g.DrawLine(p, 12f, 10.5f, 12f, 12f);
        }

        private static void Table(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 1.5f, 2.5f, 13f, 11f);
            g.DrawLine(p, 1.5f, 6f, 14.5f, 6f);
            g.DrawLine(p, 8f, 6f, 8f, 13.5f);
        }

        private static void Eraser(Graphics g, Pen p)
        {
            PointF[] body = new PointF[]
            {
                new PointF(2f, 11f), new PointF(8.5f, 4.5f), new PointF(13f, 9f),
                new PointF(6.5f, 15.5f)
            };
            g.DrawPolygon(p, body);
            g.DrawLine(p, 6.7f, 6.7f, 11.2f, 11.2f);
        }

        private static void Wand(Graphics g, Pen p)
        {
            g.DrawLine(p, 2.5f, 13.5f, 9.5f, 6.5f);
            g.DrawLine(p, 12.5f, 2.5f, 12.5f, 5.5f);
            g.DrawLine(p, 11f, 4f, 14f, 4f);
            g.DrawLine(p, 13.5f, 8f, 14.5f, 8f);
        }

        private static void Info(Graphics g, Pen p)
        {
            g.DrawEllipse(p, 1.5f, 1.5f, 13f, 13f);
            g.DrawLine(p, 8f, 4.5f, 8f, 4.6f);
            g.DrawLine(p, 8f, 7f, 8f, 11.5f);
        }

        private static void Certificate(Graphics g, Pen p)
        {
            // certificate: bordered card with text lines and a seal ribbon
            g.DrawRectangle(p, 1.5f, 2f, 13f, 10f);
            g.DrawLine(p, 3.5f, 4.5f, 9f, 4.5f);
            g.DrawLine(p, 3.5f, 6.5f, 7.5f, 6.5f);
            g.DrawEllipse(p, 9.5f, 7.5f, 4f, 4f);
            g.DrawLine(p, 10.5f, 11.5f, 10.5f, 14f);
            g.DrawLine(p, 12.5f, 11.5f, 12.5f, 14f);
        }

        private static void Code(Graphics g, Pen p)
        {
            g.DrawLine(p, 5.5f, 4f, 2f, 8f);
            g.DrawLine(p, 2f, 8f, 5.5f, 12f);
            g.DrawLine(p, 10.5f, 4f, 14f, 8f);
            g.DrawLine(p, 14f, 8f, 10.5f, 12f);
        }

        private static void LockGlyph(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 3f, 7f, 10f, 7f);
            g.DrawArc(p, 5f, 2.5f, 6f, 7f, 180f, 180f);
            g.DrawLine(p, 8f, 10f, 8f, 11.5f);
        }

        private static void Generic(Graphics g, Pen p)
        {
            g.DrawRectangle(p, 2f, 2f, 12f, 12f);
            g.DrawEllipse(p, 6.5f, 6.5f, 3f, 3f);
        }

        private static Bitmap Generic()
        {
            Bitmap bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(Ink, 1.5f))
                {
                    Generic(g, p);
                }
            }
            return bmp;
        }
    }
}
