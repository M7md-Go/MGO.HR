using System;
using System.Collections.Generic;
using HR.BLL;
using HR.Entities;

namespace HR.UI.UI
{
    /// <summary>
    /// Single shared resolver from free text (employee code or name) to an
    /// exact employee. Root-cause fix for "first match wins": the code is
    /// matched exactly first; name matches are accepted only when unique
    /// (otherwise the caller shows the ambiguity error).
    /// </summary>
    internal static class EmployeeResolve
    {
        /// <summary>Resolves text to an employee; on failure returns null with a reason in resolveError.</summary>
        internal static Employee FromText(string text, out string resolveError)
        {
            resolveError = null;
            string candidate = (text ?? string.Empty).Trim();
            if (candidate.Length == 0)
            {
                return null;

            }
            if (IsDigitsOnly(candidate))
            {
                Employee byCode = EmployeeBLL.GetByCode(candidate, true);
                if (byCode != null)
                {
                    return byCode;
                }
            }

            EmployeeSearchFilter filter = new EmployeeSearchFilter();
            filter.Text = candidate;
            filter.IncludeArchived = true;
            filter.PageSize = 8;
            List<Employee> matches = EmployeeBLL.Search(filter);

            foreach (Employee match in matches)
            {
                if (string.Equals(match.EmployeeCode, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return match;
                }
            }
            if (matches.Count == 1)
            {
                return matches[0];
            }
            if (matches.Count == 0)
            {
                return null;
            }
            resolveError = "المطابقة لـ «" + candidate + "» غير محددة (" + matches.Count +
                " موظفين) — أدخل رقم الموظف كاملًا.";
            return null;
        }

        /// <summary>
        /// Resolves free filter text to a single employee id for list screens;
        /// null = no filter (empty text). Throws BusinessException on ambiguous
        /// or unmatched text: the old per-form copies used "first match wins"
        /// and showed everything when nothing matched, which risks reading
        /// another employee's rows as if filtered.
        /// </summary>
        internal static int? ToId(string text)
        {
            string resolveError;
            Employee employee = FromText(text, out resolveError);
            if (employee != null)
            {
                return employee.EmployeeId;
            }
            if (resolveError == null && (text ?? string.Empty).Trim().Length > 0)
            {
                resolveError = "\u0644\u0627 \u064a\u0648\u062c\u062f \u0645\u0648\u0638\u0641 \u0645\u0637\u0627\u0628\u0642 \u0644\u0640 \u00ab" + text.Trim() + "\u00bb.";
            }
            if (resolveError != null)
            {
                throw new HR.BLL.BusinessException(resolveError);
            }
            return null;
        }

        private static bool IsDigitsOnly(string value)
        {
            foreach (char digit in value)
            {
                if (!char.IsDigit(digit))
                {
                    return false;
                }
            }
            return value.Length > 0;
        }
    }
}
