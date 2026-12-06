using System;
using System.Globalization;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL
{
    /// <summary>
    /// Time-based licensing: the agreement expiry date lives in the
    /// Sec.LicenseExpiry setting (yyyy-MM-dd; empty = unlimited). Login is
    /// hard-gated once today is past the expiry date, the running session is
    /// closed by the FrmMain timer, and the status is surfaced in the splash
    /// and About screens. Renewal per the developer/company agreement: set a
    /// new date from the Settings screen (Settings.Manage) before expiry, or
    /// directly in the AppSettings row afterwards.
    /// </summary>
    public static class LicenseBLL
    {
        public const string ExpirySettingKey = "Sec.LicenseExpiry";

        /// <summary>Pure parse: yyyy-MM-dd (invariant). Empty/null/unparsable = null (unlimited) - unit-tested.</summary>
        public static DateTime? ParseExpiry(string raw)
        {
            string text = (raw ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return null;
            }
            DateTime parsed;
            if (!DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return null;
            }
            return parsed.Date;
        }

        public static DateTime? GetExpiry()
        {
            return ParseExpiry(SettingsBLL.GetString(ExpirySettingKey, null));
        }

        /// <summary>Days left (negative = expired); null = unlimited.</summary>
        public static int? DaysRemaining()
        {
            DateTime? expiry = GetExpiry();
            if (expiry == null)
            {
                return null;
            }
            return (int)(expiry.Value - DateTime.Now.Date).TotalDays;
        }

        public static bool IsExpired()
        {
            int? days = DaysRemaining();
            return days != null && days.Value < 0;
        }

        /// <summary>Hard login gate: refuses every login once the licence expired.</summary>
        public static void EnsureLoginAllowed()
        {
            if (IsExpired())
            {
                throw new BusinessException("انتهت صلاحية ترخيص النظام بتاريخ " + GetExpiry().Value.ToString("yyyy-MM-dd") + ".\n"
                    + "يُرجى التواصل مع مطوّر النظام للتجديد.");
            }
        }

        /// <summary>Arabic one-line status for the splash/About screens (never throws).</summary>
        public static string StatusLine()
        {
            int? days = DaysRemaining();
            if (days == null)
            {
                return "الترخيص: غير محدود";
            }
            if (days.Value < 0)
            {
                return "الترخيص: منتهٍ منذ " + (-days.Value) + " يوم — التواصل مع المطوّر للتجديد";
            }
            if (days.Value == 0)
            {
                return "الترخيص: ينتهي اليوم";
            }
            return "الترخيص: سارٍ حتى " + GetExpiry().Value.ToString("yyyy-MM-dd") + " (باقي " + days.Value + " يومًا)";
        }

        /// <summary>Sets/clears the expiry date (permission "Settings.Manage";
        /// the change is audited by SettingsBLL.Save as Settings.Save).</summary>
        public static void SetExpiry(DateTime? expiry)
        {
            AppContext.RequirePermission("Settings.Manage");
            SettingsBLL.Save(ExpirySettingKey, expiry == null
                ? string.Empty
                : expiry.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
    }
}
