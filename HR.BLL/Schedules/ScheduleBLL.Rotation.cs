using System;
using System.Collections.Generic;
using System.Globalization;
using HR.DAL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.BLL
{
    /// <summary>Rotation templates (Sch.RotationTemplates) and the pre-scan for adjacent-day continuous-work conflicts used by the save pre-approval door.</summary>
    public static partial class ScheduleBLL
    {
        // ---------------- rotation templates (RosterCore lesson) ----------------

        /// <summary>Names of the stored rotation templates (RotationTemplates
        /// table, ENT2). The legacy Sch.RotationTemplates settings string is
        /// seeded into the table once and is kept as a fallback when the table
        /// is still empty (format: name=CODE:count,CODE:count;name2=... ;
        /// DEF=default fill shift, REST=rest).</summary>
        public static List<string> RotationTemplateNames()
        {
            List<string> stored = RotationTemplateBLL.Names();
            if (stored != null && stored.Count > 0)
            {
                return stored;
            }
            return ParseRotationTemplateNames(SettingsBLL.GetString("Sch.RotationTemplates", ""));
        }

        /// <summary>PURE: parses the raw Sch.RotationTemplates value into the list
        /// of template names (entries without '=' are skipped, names are trimmed).
        /// No settings access, no database - fully regression-testable (SC3).</summary>
        public static List<string> ParseRotationTemplateNames(string raw)
        {
            List<string> names = new List<string>();
            string[] templates = raw.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string template in templates)
            {
                string trimmed = template.Trim();
                int eq = trimmed.IndexOf('=');
                if (eq > 0)
                {
                    names.Add(trimmed.Substring(0, eq).Trim());
                }
            }
            return names;
        }

        /// <summary>Parses one rotation template into its (shiftCode, dayCount) pattern.
        /// Reads the stored RotationTemplates table first (ENT2); falls back to the
        /// legacy Sch.RotationTemplates settings string when the name is not stored.</summary>
        public static List<KeyValuePair<string, int>> RotationTemplateSpec(string templateName)
        {
            List<KeyValuePair<string, int>> stored = RotationTemplateBLL.Pattern(templateName);
            if (stored != null && stored.Count > 0)
            {
                return stored;
            }
            return ParseRotationTemplateSpec(SettingsBLL.GetString("Sch.RotationTemplates", ""), templateName);
        }

        /// <summary>PURE: parses the raw Sch.RotationTemplates value and returns the
        /// (shiftCode, dayCount) pattern of the named template. Codes are uppercased;
        /// entries without a valid CODE:count pair are skipped; throws
        /// BusinessException for a non-positive count, an empty pattern or an
        /// unknown template name. No settings access, no database (SC4).</summary>
        public static List<KeyValuePair<string, int>> ParseRotationTemplateSpec(string raw, string templateName)
        {
            string[] templates = raw.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string template in templates)
            {
                string trimmed = template.Trim();
                int eq = trimmed.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }
                if (!string.Equals(trimmed.Substring(0, eq).Trim(), templateName, StringComparison.Ordinal))
                {
                    continue;
                }
                List<KeyValuePair<string, int>> pattern = new List<KeyValuePair<string, int>>();
                string[] parts = trimmed.Substring(eq + 1).Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    string item = part.Trim();
                    int colon = item.IndexOf(':');
                    if (colon <= 0)
                    {
                        continue;
                    }
                    string code = item.Substring(0, colon).Trim().ToUpperInvariant();
                    int count;
                    if (!int.TryParse(item.Substring(colon + 1).Trim(), out count) || count <= 0)
                    {
                        throw new BusinessException("قالب دوري غير صالح: العدد بعد النقطتين يجب أن يكون رقماً أكبر من صفر (" + item + ").");
                    }
                    pattern.Add(new KeyValuePair<string, int>(code, count));
                }
                if (pattern.Count == 0)
                {
                    throw new BusinessException("قالب دوري فارغ أو غير صالح: " + templateName);
                }
                return pattern;
            }
            throw new BusinessException("لا يوجد قالب دوري بهذا الاسم: " + templateName);
        }

        /// <summary>Builds a one-employee full-month cell map by cycling a rotation
        /// pattern from day 1. Each entry contributes its DayCount CONSECUTIVE
        /// days (ENT2 decision — the parsed count is applied, closing the SC5b2
        /// gap where one day per entry was cycled). Work slots fall back to the
        /// rest shift on public holidays; DEF = default fill shift, REST = rest
        /// shift, other codes resolve through the passed shift dictionary by
        /// ShiftCode.</summary>
        public static Dictionary<int, Dictionary<int, int>> ApplyRotation(int year, int month,
            List<KeyValuePair<string, int>> pattern, Dictionary<int, Shift> shifts,
            int? defaultShiftId, int? restShiftId, HashSet<int> holidayDays)
        {
            if (pattern == null || pattern.Count == 0)
            {
                throw new BusinessException("نمط الدوران فارغ.");
            }
            if (defaultShiftId == null)
            {
                throw new BusinessException("لا يمكن تطبيق النمط: لا توجد وردية ملء افتراضية — حدد وردية العمل أولاً.");
            }
            if (restShiftId == null)
            {
                throw new BusinessException("لا يمكن تطبيق النمط: لا توجد وردية راحة (كود FR) — أضفها من شاشة الورديات.");
            }
            List<int> patternIds = new List<int>();
            foreach (KeyValuePair<string, int> pair in pattern)
            {
                int resolvedId;
                if (pair.Key == "DEF")
                {
                    resolvedId = defaultShiftId.Value;
                }
                else if (pair.Key == "REST")
                {
                    resolvedId = restShiftId.Value;
                }
                else
                {
                    bool found = false;
                    resolvedId = 0;
                    foreach (Shift shift in shifts.Values)
                    {
                        if (string.Equals(shift.ShiftCode, pair.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            resolvedId = shift.ShiftId;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        throw new BusinessException("القالب يشير إلى كود وردية غير موجود: " + pair.Key);
                    }
                }
                // ENT2: the parsed count is APPLIED — the slot repeats for its
                // day count (parser and BLL validation reject counts < 1; the
                // defensive floor keeps legacy callers safe).
                int repeats = pair.Value < 1 ? 1 : pair.Value;
                for (int repeat = 0; repeat < repeats; repeat++)
                {
                    patternIds.Add(resolvedId);
                }
            }
            int daysInMonth = DateTime.DaysInMonth(year, month);
            int cursor = 0;
            Dictionary<int, Dictionary<int, int>> cells = new Dictionary<int, Dictionary<int, int>>();
            Dictionary<int, int> row = new Dictionary<int, int>();
            for (int day = 1; day <= daysInMonth; day++)
            {
                int shiftId = patternIds[cursor % patternIds.Count];
                cursor++;
                if (holidayDays != null && holidayDays.Contains(day))
                {
                    Shift chosen;
                    if (shifts.TryGetValue(shiftId, out chosen) && !IsRest(chosen))
                    {
                        shiftId = restShiftId.Value;
                    }
                }
                row[day] = shiftId;
            }
            cells[1] = row;
            return cells;
        }

        /// <summary>Pre-scan for the UI: lists adjacent-day conflicts (overlap or
        /// continuous work beyond Sch.MaxContinuousHours) WITHOUT throwing, so the
        /// caller can ask for a pre-approval confirmation before saving (RosterCore lesson).</summary>
        public static List<string> ContinuousOverruns(int year, int month, List<Employee> employees,
            Dictionary<int, Dictionary<int, int>> cells, Dictionary<int, Shift> shifts)
        {
            List<string> overruns = new List<string>();
            if (cells == null || cells.Count == 0 || shifts == null || shifts.Count == 0)
            {
                return overruns;
            }
            int maxContinuousHours = SettingsBLL.GetInt("Sch.MaxContinuousHours", 24);
            int daysInMonth = DateTime.DaysInMonth(year, month);
            foreach (Employee employee in employees)
            {
                if (!cells.ContainsKey(employee.EmployeeId))
                {
                    continue;
                }
                Dictionary<int, int> days = cells[employee.EmployeeId];
                string who = " للموظف '" + (employee.EmployeeCode ?? employee.EmployeeId.ToString()) + "'";
                for (int day = 1; day < daysInMonth; day++)
                {
                    int shiftAId;
                    int shiftBId;
                    if (!days.TryGetValue(day, out shiftAId) || !days.TryGetValue(day + 1, out shiftBId))
                    {
                        continue;
                    }
                    Shift shiftA;
                    Shift shiftB;
                    if (!shifts.TryGetValue(shiftAId, out shiftA) || !shifts.TryGetValue(shiftBId, out shiftB))
                    {
                        continue;
                    }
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
                    if (endAbsolute > startAbsolute)
                    {
                        overruns.Add("تعارض تعاقب يومَي " + day + "-" + (day + 1) + who);
                    }
                    else if (endAbsolute == startAbsolute && durationAMin + durationBMin > maxContinuousHours * 60)
                    {
                        overruns.Add("عمل متواصل يتجاوز " + maxContinuousHours + " ساعة في يومَي " + day + "-" + (day + 1) + who);
                    }
                }
            }
            return overruns;
        }
    }
}
