using System;
using System.Collections.Generic;
using System.Globalization;
using HR.DAL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.BLL
{
    /// <summary>Rule-8 grid validation of the monthly schedule: cell bounds, BR-09 shift anti-mixing, night-shift overlap and continuous hours, weekly bounds, consecutive-work-days and the monthly target; plus the shared period guard.</summary>
    public static partial class ScheduleBLL
    {
        // ---------------- validation (rule 8) ----------------

        /// <summary>Runs every business rule on the in-memory grid; throws Arabic BusinessException.</summary>
        public static void ValidateCells(int year, int month, List<Employee> employees,
            Dictionary<int, Dictionary<int, int>> cells, Dictionary<int, Shift> shifts)
        {
            ValidateCells(year, month, employees, cells, shifts, false);
        }

        /// <summary>Full validation with the optional pre-approved continuous-overrun bypass.</summary>
        public static void ValidateCells(int year, int month, List<Employee> employees,
            Dictionary<int, Dictionary<int, int>> cells, Dictionary<int, Shift> shifts,
            bool allowContinuousOverrun)
        {
            ValidatePeriod(year, month);
            int daysInMonth = DateTime.DaysInMonth(year, month);
            Dictionary<int, Employee> byId = new Dictionary<int, Employee>();
            foreach (Employee employee in employees)
            {
                byId[employee.EmployeeId] = employee;
            }

            string mixPolicy = SettingsBLL.GetString("Sch.MixPolicy", "Both");
            if (string.IsNullOrWhiteSpace(mixPolicy))
            {
                mixPolicy = "Both";
            }
            List<DayOfWeek> restDays = WeekRestDays.Parse(SettingsBLL.GetString(WeekRestDays.SettingKey, WeekRestDays.DefaultDays));
            DayOfWeek weekAnchor = WeekRestDays.WeekStartAfterRest(restDays);
            int minWeeklyHours = SettingsBLL.GetInt("Sch.MinWeeklyHours", 36);
            int maxWeeklyHours = SettingsBLL.GetInt("Sch.MaxWeeklyHours", 42);
            int maxContinuousHours = SettingsBLL.GetInt("Sch.MaxContinuousHours", 24);
            int maxConsecutiveDays = SettingsBLL.GetInt("Sch.MaxConsecutiveWorkDays", 6);
            int targetMonthlyHours = SettingsBLL.GetInt("Sch.TargetMonthlyHours", 0);

            foreach (KeyValuePair<int, Dictionary<int, int>> employeePair in cells)
            {
                Employee employee;
                byId.TryGetValue(employeePair.Key, out employee);
                string who = employee != null ? " للموظف '" + employee.EmployeeCode + " - " + employee.FullNameAr + "'" : "";
                Dictionary<int, int> days = employeePair.Value;

                foreach (KeyValuePair<int, int> dayPair in days)
                {
                    if (dayPair.Key < 1 || dayPair.Key > daysInMonth)
                    {
                        throw new BusinessException("يوم غير صالح (" + dayPair.Key + ") في جدول الشهر" + who + ".");
                    }
                    if (!shifts.ContainsKey(dayPair.Value))
                    {
                        throw new BusinessException("وردية غير موجودة (رقم " + dayPair.Value + ") في يوم " + dayPair.Key + who + ". أعد تحميل الورديات.");
                    }
                }

                if (!string.Equals(mixPolicy, "Off", StringComparison.OrdinalIgnoreCase))
                {
                    Shift firstShift = null;
                    int? firstDay = null;
                    foreach (KeyValuePair<int, int> dayPair in days)
                    {
                        Shift shift = shifts[dayPair.Value];
                        if (IsRest(shift))
                        {
                            continue;
                        }
                        if (firstShift == null)
                        {
                            firstShift = shift;
                            firstDay = dayPair.Key;
                            continue;
                        }
                        if (!MixAllowed(firstShift, shift, mixPolicy))
                        {
                            throw new BusinessException("يوم " + dayPair.Key + who + ": الوردية '" + DescribeShift(shift) +
                                "' لا يجوز خلطها مع الوردية '" + DescribeShift(firstShift) + "' المختارة في اليوم " + firstDay +
                                " — منع خلط ورديات العمل المختلفة المدة أو الصنف مفعل (BR-09). يمكن تغيير السياسة من الإعدادات: Sch.MixPolicy.");
                        }
                    }
                }

                for (int day = 1; day < daysInMonth; day++)
                {
                    int shiftAId;
                    int shiftBId;
                    if (!days.TryGetValue(day, out shiftAId) || !days.TryGetValue(day + 1, out shiftBId))
                    {
                        continue;
                    }
                    Shift shiftA = shifts[shiftAId];
                    Shift shiftB = shifts[shiftBId];
                    if (IsRest(shiftA) || IsRest(shiftB) || shiftA.DurationHrs == null || shiftB.DurationHrs == null)
                    {
                        continue;
                    }
                    int? startAMin = TimeHelper.ParseMinutes(shiftA.StartTime);
                    int? startBMin = TimeHelper.ParseMinutes(shiftB.StartTime);
                    if (startAMin == null || startBMin == null)
                    {
                        continue;
                    }
                    int durationAMin = Convert.ToInt32(Math.Round(shiftA.DurationHrs.Value * 60f));
                    int durationBMin = Convert.ToInt32(Math.Round(shiftB.DurationHrs.Value * 60f));
                    bool crosses = startAMin.Value + durationAMin > 1440;
                    int endTOD = (startAMin.Value + durationAMin) % 1440;
                    long endAbsolute = (day + (crosses ? 1 : 0)) * 1440L + endTOD;
                    long startAbsolute = (day + 1) * 1440L + startBMin.Value;
                    if (endAbsolute > startAbsolute && !allowContinuousOverrun)
                    {
                        throw new BusinessException("تعارض تعاقب يومَي " + day + "-" + (day + 1) + who +
                            ": وردية اليوم " + day + " لا تنتهي قبل بداية وردية اليوم " + (day + 1) + ".");
                    }
                    if (endAbsolute == startAbsolute && durationAMin + durationBMin > maxContinuousHours * 60
                        && !allowContinuousOverrun)
                    {
                        throw new BusinessException("وردية " + day + "-" + (day + 1) + who + ": عمل متواصل يتجاوز " +
                            maxContinuousHours + " ساعة — ممنوع (قاعدة 8-2).");
                    }
                }

                for (int day = 1; day <= daysInMonth; day++)
                {
                    DateTime weekStart = new DateTime(year, month, day);
                    if (weekStart.DayOfWeek != weekAnchor || day + 6 > daysInMonth)
                    {
                        continue;
                    }
                    int scheduledDays = 0;
                    double weekHours = 0;
                    bool weekComplete = true;
                    for (int offset = 0; offset < 7; offset++)
                    {
                        int shiftId;
                        if (!days.TryGetValue(day + offset, out shiftId) || !shifts.ContainsKey(shiftId))
                        {
                            weekComplete = false;
                            break;
                        }
                        Shift shift = shifts[shiftId];
                        if (!IsRest(shift) && shift.DurationHrs != null)
                        {
                            scheduledDays++;
                            weekHours += shift.DurationHrs.Value;
                        }
                    }
                    if (!weekComplete || scheduledDays == 0)
                    {
                        continue;
                    }
                    if (weekHours < minWeeklyHours || weekHours > maxWeeklyHours)
                    {
                        throw new BusinessException("الأسبوع " + day + " إلى " + (day + 6) + who + ": إجمالي " +
                            weekHours.ToString("0.#") + " ساعة خارج الحدود الأسبوعية (" + minWeeklyHours + "–" +
                            maxWeeklyHours + ") — قاعدتا 8-4 و8-5.");
                    }
                }

                // Rule (RosterCore): no more than Sch.MaxConsecutiveWorkDays
                // consecutive scheduled work days inside the month.
                if (maxConsecutiveDays > 0)
                {
                    int consecutive = 0;
                    for (int day = 1; day <= daysInMonth; day++)
                    {
                        int dayShiftId;
                        Shift dayShift;
                        if (days.TryGetValue(day, out dayShiftId) && shifts.TryGetValue(dayShiftId, out dayShift)
                            && !IsRest(dayShift))
                        {
                            consecutive++;
                            if (consecutive > maxConsecutiveDays)
                            {
                                throw new BusinessException("موظف" + who + ": " + maxConsecutiveDays
                                    + " أيام عمل متتابعة تنتهي في يوم " + day
                                    + " — الحد المسموح لأقصى " + maxConsecutiveDays
                                    + " أيام عمل متتابعة (Sch.MaxConsecutiveWorkDays).");
                            }
                        }
                        else
                        {
                            consecutive = 0;
                        }
                    }
                }

                // Rule (RosterCore): monthly target hours (0 = disabled via Sch.TargetMonthlyHours).
                if (targetMonthlyHours > 0)
                {
                    double monthHours = 0;
                    foreach (KeyValuePair<int, int> monthPair in days)
                    {
                        Shift monthShift;
                        if (shifts.TryGetValue(monthPair.Value, out monthShift) && !IsRest(monthShift)
                            && monthShift.DurationHrs != null)
                        {
                            monthHours += monthShift.DurationHrs.Value;
                        }
                    }
                    if (monthHours < targetMonthlyHours)
                    {
                        throw new BusinessException("ساعات الشهر" + who + ": " + monthHours.ToString("0.#")
                            + " ساعة أقل من الهدف الشهري (" + targetMonthlyHours
                            + " ساعة) — لا يمكن الحفظ (قاعدة الهدف الشهري).");
                    }
                }
            }
        }

        private static bool IsRest(Shift shift)
        {
            return string.Equals(shift.CategoryCode, "Rest", StringComparison.Ordinal) ||
                   string.Equals(shift.ShiftCode, "FR", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>BR-09: decides whether two work shifts may coexist in one employee's
        /// month under the configured policy (Sch.MixPolicy = Off / Category / Duration / Both).</summary>
        private static bool MixAllowed(Shift first, Shift other, string policy)
        {
            bool sameCategory = string.Equals(first.CategoryCode, other.CategoryCode, StringComparison.Ordinal);
            bool sameDuration = string.Equals(DurationBucket(first), DurationBucket(other), StringComparison.Ordinal);
            if (string.Equals(policy, "Category", StringComparison.OrdinalIgnoreCase))
            {
                return sameCategory;
            }
            if (string.Equals(policy, "Duration", StringComparison.OrdinalIgnoreCase))
            {
                return sameDuration;
            }
            return sameCategory && sameDuration;
        }

        /// <summary>Effective shift duration bucket rounded to the nearest half hour —
        /// makes the 7-hour shift never interchangeable with 6/9/12/24-hour shifts.</summary>
        private static string DurationBucket(Shift shift)
        {
            if (shift.DurationHrs == null)
            {
                return "?";
            }
            double bucket = Math.Round(shift.DurationHrs.Value * 2.0, MidpointRounding.AwayFromZero) / 2.0;
            return bucket.ToString("0.#", CultureInfo.InvariantCulture);
        }

        /// <summary>Arabic shift description (code, name, category, duration) used in BR-09 messages.</summary>
        private static string DescribeShift(Shift shift)
        {
            return (shift.ShiftCode ?? "?") + " " + (shift.ShiftName ?? "?") +
                   " — صنف '" + (shift.CategoryCode ?? "بدون صنف") + "' — مدة " + DurationBucket(shift) + " ساعة";
        }

        private static int CountCells(Dictionary<int, Dictionary<int, int>> cells)
        {
            int total = 0;
            foreach (KeyValuePair<int, Dictionary<int, int>> pair in cells)
            {
                total += pair.Value.Count;
            }
            return total;
        }

        /// <summary>Pure period-bounds guard (year 2000-2100, month 1-12) -
        /// public so the SC6 regression test can pin the accepted ranges.</summary>
        public static void ValidatePeriod(int year, int month)
        {
            if (year < 2000 || year > 2100)
            {
                throw new BusinessException("السنة يجب أن تكون بين 2000 و 2100.");
            }
            if (month < 1 || month > 12)
            {
                throw new BusinessException("الشهر يجب أن يكون بين 1 و 12.");
            }
        }
    }
}
