using System;

namespace LicenseStudio
{
    /// <summary>
    /// Subscription plans for per-company licensing: fixed month durations
    /// (1 / 3 / 6 / 12 / 24), unlimited, or a custom month count. The expiry
    /// is computed from the subscription base date (issue day for a new
    /// subscription; the previous active expiry for a renewal so no time is
    /// lost between subscriptions).
    /// </summary>
    public class SubscriptionPlan
    {
        public readonly string Name;
        public readonly int? Months;   // null = unlimited

        public SubscriptionPlan(string name, int? months)
        {
            Name = name;
            Months = months;
        }

        public static readonly SubscriptionPlan Monthly = new SubscriptionPlan("\u0634\u0647\u0631 \u0648\u0627\u062d\u062f", 1);
        public static readonly SubscriptionPlan Quarterly = new SubscriptionPlan("3 \u0623\u0634\u0647\u0631", 3);
        public static readonly SubscriptionPlan SemiAnnual = new SubscriptionPlan("6 \u0623\u0634\u0647\u0631", 6);
        public static readonly SubscriptionPlan Annual = new SubscriptionPlan("\u0633\u0646\u0629 \u0643\u0627\u0645\u0644\u0629", 12);
        public static readonly SubscriptionPlan TwoYears = new SubscriptionPlan("\u0633\u0646\u062a\u0627\u0646", 24);
        public static readonly SubscriptionPlan Unlimited = new SubscriptionPlan("\u063a\u064a\u0631 \u0645\u062d\u062f\u0648\u062f", null);

        public static readonly SubscriptionPlan[] Standard = new SubscriptionPlan[]
        {
            Monthly, Quarterly, SemiAnnual, Annual, TwoYears, Unlimited
        };

        /// <summary>Pure: expiry = base + N months (null months = unlimited).</summary>
        public static DateTime? ComputeExpiry(DateTime baseDate, int? months)
        {
            if (months == null)
            {
                return null;
            }
            return baseDate.Date.AddMonths(months.Value);
        }

        /// <summary>Pure: days from today until expiry (negative = expired; null = unlimited).</summary>
        public static int? DaysRemaining(DateTime today, DateTime? expiresAt)
        {
            if (expiresAt == null)
            {
                return null;
            }
            return (int)(expiresAt.Value.Date - today.Date).TotalDays;
        }

        /// <summary>Pure: the base date a renewal counts from — the still-running active
        /// expiry when it is in the future (no lost days), otherwise today.</summary>
        public static DateTime RenewalBase(DateTime today, DateTime? latestActiveExpiry)
        {
            if (latestActiveExpiry != null && latestActiveExpiry.Value.Date > today.Date)
            {
                return latestActiveExpiry.Value.Date;
            }
            return today.Date;
        }
    }
}
