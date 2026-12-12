using System;
using System.Collections.Generic;
using HR.DAL;
using HR.Entities;
using HR.Helpers;
using AppContext = HR.Helpers.AppContext;

namespace HR.BLL
{
    /// <summary>
    /// General month lock. The MonthlyShiftLocks row that historically gated only
    /// the monthly schedule now gates every write in the locked month: attendance
    /// recalculation, adjustments, fingerprint logs (manual + import), leaves,
    /// missions, overtime, penalties, public holidays and schedule change flow.
    /// Lock/unlock are permission-gated (System.MonthLock, plus the legacy
    /// Schedule.Approve / Schedule.Unlock keys so the schedule screen keeps
    /// working) and audited; unlocking requires a mandatory reason. The guard is
    /// hard — nobody writes into a locked month, the controlled way in is
    /// unlocking first.
    /// </summary>
    public static class MonthLockBLL
    {
        public static bool IsLocked(int year, int month)
        {
            MonthlyShiftLock lockRow = ScheduleDAL.GetLock(year, month);
            return lockRow != null && lockRow.IsLocked == true;
        }

        public static void LockMonth(int year, int month)
        {
            AppContext.RequireAnyPermission(new string[] { "System.MonthLock", "Schedule.Approve" });
            ValidatePeriod(year, month);
            int? userId = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            ScheduleDAL.SetLock(year, month, true, userId, null);
            AuditBLL.Log("MonthLock.Lock", "MonthlyShiftLocks", MonthKey(year, month), null, "IsLocked=True");
        }

        public static void UnlockMonth(int year, int month, string reason)
        {
            AppContext.RequireAnyPermission(new string[] { "System.MonthLock", "Schedule.Unlock" });
            ValidatePeriod(year, month);
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new BusinessException("سبب فتح الشهر المقفل إلزامي (يُسجَّل في سجل العمليات).");
            }
            int? userId = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            ScheduleDAL.SetLock(year, month, false, userId, reason.Trim());
            AuditBLL.Log("MonthLock.Unlock", "MonthlyShiftLocks", MonthKey(year, month), "IsLocked=True",
                "IsLocked=False, Reason=" + reason.Trim());
        }

        public static List<MonthlyShiftLock> LockedMonths()
        {
            return ScheduleDAL.GetLockedMonths();
        }

        /// <summary>Throws BusinessException when the month of the date is locked.</summary>
        public static void EnforceOpen(DateTime date)
        {
            date = date.Date;
            if (IsLocked(date.Year, date.Month))
            {
                throw Locked(MonthKey(date.Year, date.Month));
            }
        }

        /// <summary>Throws BusinessException when any month touched by the range is locked.</summary>
        public static void EnforceOpen(DateTime from, DateTime to)
        {
            if (from > to)
            {
                DateTime swap = from;
                from = to;
                to = swap;
            }
            foreach (string key in MonthKeysBetween(from, to))
            {
                int separator = key.IndexOf('-');
                int year = int.Parse(key.Substring(0, separator));
                int month = int.Parse(key.Substring(separator + 1));
                if (IsLocked(year, month))
                {
                    throw Locked(key);
                }
            }
        }

        /// <summary>Pure zero-padded month key ("2026-03") — unit-tested.</summary>
        public static string MonthKey(int year, int month)
        {
            return year.ToString("0000") + "-" + month.ToString("00");
        }

        /// <summary>Pure expansion of a date range to the ordered month keys it touches — unit-tested.</summary>
        public static List<string> MonthKeysBetween(DateTime from, DateTime to)
        {
            List<string> keys = new List<string>();
            if (from > to)
            {
                DateTime swap = from;
                from = to;
                to = swap;
            }
            int year = from.Year;
            int month = from.Month;
            while (year < to.Year || (year == to.Year && month <= to.Month))
            {
                keys.Add(MonthKey(year, month));
                month++;
                if (month > 12)
                {
                    month = 1;
                    year++;
                }
            }
            return keys;
        }

        private static BusinessException Locked(string key)
        {
            return new BusinessException("الشهر " + key + " مُقفل — لا يمكن الإضافة أو التعديل على أي بيانات فيه.\n"
                + "للتعديل: افتح الشهر من شاشة أقفال الأشهر مع تسجيل السبب (يُسجَّل في سجل العمليات).");
        }

        private static void ValidatePeriod(int year, int month)
        {
            if (year < 2000 || year > 2100)
            {
                throw new BusinessException("السنة خارج النطاق المسموح (2000–2100).");
            }
            if (month < 1 || month > 12)
            {
                throw new BusinessException("الشهر يجب أن يكون بين 1 و 12.");
            }
        }
    }
}
