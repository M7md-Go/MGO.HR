using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.UI.UI
{
    /// <summary>Editing actions of FrmMonthlySchedule (partial): save, fill,
    /// copy/paste row/day/week/previous month, undo, month lock/unlock.</summary>
    partial class FrmMonthlySchedule
    {
        private int? DefaultShiftId()
        {
            object value = _cboDefaultShift.SelectedValue;
            if (value is int)
            {
                return (int)value;
            }
            return null;
        }

        private Dictionary<int, int> RowCells(int employeeId)
        {
            Dictionary<int, int> days;
            if (!_cells.TryGetValue(employeeId, out days))
            {
                days = new Dictionary<int, int>();
                _cells[employeeId] = days;
            }
            return days;
        }

        private static Dictionary<int, Dictionary<int, int>> Clone(Dictionary<int, Dictionary<int, int>> source)
        {
            Dictionary<int, Dictionary<int, int>> copy = new Dictionary<int, Dictionary<int, int>>();
            foreach (KeyValuePair<int, Dictionary<int, int>> pair in source)
            {
                copy[pair.Key] = new Dictionary<int, int>(pair.Value);
            }
            return copy;
        }

        /// <summary>Day number starting the operational week (Sch.RestDays-derived anchor)
        /// that contains the given day.</summary>
        private int WeekStartDay(int day)
        {
            DateTime date = new DateTime(_data.Year, _data.Month, day);
            List<DayOfWeek> restDays = _restDays != null && _restDays.Count > 0
                ? _restDays
                : WeekRestDays.Parse(null);
            int anchor = (int)WeekRestDays.WeekStartAfterRest(restDays);
            int offset = ((int)date.DayOfWeek - anchor + 7) % 7;
            return day - offset;
        }

        private void RequireLoadedMonth()
        {
            if (_data == null)
            {
                throw new BusinessException("حمّل الشهر أولًا.");
            }
        }

        // ---------------- actions ----------------

        private void OnSaveClick()
        {
            try
            {
                RequireLoadedMonth();
                List<string> overruns = ScheduleBLL.ContinuousOverruns(
                    _data.Year, _data.Month, _data.Employees, _cells, _data.Shifts);
                bool preApproved = false;
                if (overruns.Count > 0 && AppContext.HasPermission("Schedule.Unlock"))
                {
                    StringBuilder message = new StringBuilder(
                        "يحتوي الجدول على تعارض/عمل متواصل يتجاوز الحد المسموح:\n");
                    for (int i = 0; i < overruns.Count && i < 5; i++)
                    {
                        message.Append("- ").Append(overruns[i]).Append("\n");
                    }
                    message.Append("هل تملك موافقة مسبقة على هذا التجاوز؟ (سيُسجَّل في سجل العمليات)");
                    preApproved = Theme.Confirm(message.ToString());
                }
                ScheduleBLL.SaveMonth(_data.Year, _data.Month, _data.Employees, _cells, _data.Shifts, preApproved);
                _snapshot = Clone(_cells);
                Theme.ShowInfo("تم حفظ الجدول الشهري " + _data.Year + "-" + _data.Month + ".");
                LoadCurrentMonth();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnSaveClick");
                Theme.ShowError("حدث خطأ أثناء حفظ الجدول الشهري.");
            }
        }

        /// <summary>Autofill: default shift every day, configured Sch.RestDays rest shift.</summary>
        private void OnFillClick()
        {
            try
            {
                RequireLoadedMonth();
                Employee employee = SelectedEmployee();
                if (employee == null)
                {
                    Theme.ShowInfo("اختر موظفًا من الجدول أولًا.");
                    return;
                }
                int? defaultShiftId = DefaultShiftId();
                if (defaultShiftId == null)
                {
                    Theme.ShowError("اختر وردية الملء من الشريط أولًا.");
                    return;
                }
                int? restShiftId = RestShiftId();
                Dictionary<int, int> days = RowCells(employee.EmployeeId);
                days.Clear();
                int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
                for (int day = 1; day <= daysInMonth; day++)
                {
                    if ((_restDays == null || _restDays.Contains(new DateTime(_data.Year, _data.Month, day).DayOfWeek)) && restShiftId != null)
                    {
                        days[day] = restShiftId.Value;
                    }
                    else
                    {
                        days[day] = defaultShiftId.Value;
                    }
                }
                RefreshGridValues();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnFillClick");
                Theme.ShowError("حدث خطأ أثناء الملء التلقائي.");
            }
        }

        private void OnCopyRowClick()
        {
            try
            {
                RequireLoadedMonth();
                Employee employee = SelectedEmployee();
                if (employee == null)
                {
                    Theme.ShowInfo("اختر موظفًا من الجدول أولًا.");
                    return;
                }
                Dictionary<int, int> days;
                if (!_cells.TryGetValue(employee.EmployeeId, out days) || days.Count == 0)
                {
                    Theme.ShowInfo("صف الموظف المحدد فارغ — لا يوجد ما يُنسخ.");
                    return;
                }
                _rowClipboard = new Dictionary<int, int>(days);
                Theme.ShowInfo("تم نسخ صف '" + employee.FullNameAr + "' (" + days.Count + " يوم).");
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnCopyRowClick");
                Theme.ShowError("حدث خطأ أثناء نسخ الصف.");
            }
        }

        private void OnPasteRowClick()
        {
            try
            {
                RequireLoadedMonth();
                if (_rowClipboard == null || _rowClipboard.Count == 0)
                {
                    Theme.ShowInfo("حافظة الصفوف فارغة — انسخ صفًا أولًا.");
                    return;
                }
                Employee employee = SelectedEmployee();
                if (employee == null)
                {
                    Theme.ShowInfo("اختر الموظف الهدف من الجدول أولًا.");
                    return;
                }
                int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
                Dictionary<int, int> days = RowCells(employee.EmployeeId);
                days.Clear();
                foreach (KeyValuePair<int, int> pair in _rowClipboard)
                {
                    if (pair.Key < 1 || pair.Key > daysInMonth)
                    {
                        continue;
                    }
                    if (!_data.Shifts.ContainsKey(pair.Value))
                    {
                        continue;
                    }
                    days[pair.Key] = pair.Value;
                }
                RefreshGridValues();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnPasteRowClick");
                Theme.ShowError("حدث خطأ أثناء لصق الصف.");
            }
        }

        private void OnCopyDayClick()
        {
            try
            {
                RequireLoadedMonth();
                int? day = SelectedDay();
                if (day == null)
                {
                    Theme.ShowInfo("اختر خانة يوم من الجدول أولًا.");
                    return;
                }
                _dayClipboard = new Dictionary<int, int>();
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    Employee employee = row.Tag as Employee;
                    if (employee == null)
                    {
                        continue;
                    }
                    int? shiftId = CellValue(employee.EmployeeId, day.Value);
                    if (shiftId != null)
                    {
                        _dayClipboard[employee.EmployeeId] = shiftId.Value;
                    }
                }
                Theme.ShowInfo("تم نسخ يوم " + day.Value + " لعدد " + _dayClipboard.Count + " موظف.");
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnCopyDayClick");
                Theme.ShowError("حدث خطأ أثناء نسخ اليوم.");
            }
        }

        private void OnPasteDayClick()
        {
            try
            {
                RequireLoadedMonth();
                if (_dayClipboard == null || _dayClipboard.Count == 0)
                {
                    Theme.ShowInfo("حافظة الأيام فارغة — انسخ يومًا أولًا.");
                    return;
                }
                int? day = SelectedDay();
                if (day == null)
                {
                    Theme.ShowInfo("اختر اليوم الهدف في الجدول أولًا.");
                    return;
                }
                Dictionary<int, DataGridViewRow> visible = new Dictionary<int, DataGridViewRow>();
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    Employee employee = row.Tag as Employee;
                    if (employee != null)
                    {
                        visible[employee.EmployeeId] = row;
                    }
                }
                foreach (KeyValuePair<int, int> pair in _dayClipboard)
                {
                    if (!visible.ContainsKey(pair.Key))
                    {
                        continue;
                    }
                    if (!_data.Shifts.ContainsKey(pair.Value))
                    {
                        continue;
                    }
                    RowCells(pair.Key)[day.Value] = pair.Value;
                }
                RefreshGridValues();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnPasteDayClick");
                Theme.ShowError("حدث خطأ أثناء لصق اليوم.");
            }
        }

        private void OnCopyWeekClick()
        {
            try
            {
                RequireLoadedMonth();
                Employee employee = SelectedEmployee();
                if (employee == null)
                {
                    Theme.ShowInfo("اختر موظفًا من الجدول أولًا.");
                    return;
                }
                int? day = SelectedDay();
                if (day == null)
                {
                    Theme.ShowInfo("اختر خانة يوم ضمن الأسبوع المراد نسخه أولًا.");
                    return;
                }
                int weekStart = WeekStartDay(day.Value);
                int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
                _weekClipboard = new Dictionary<int, int>();
                for (int offset = 0; offset < 7; offset++)
                {
                    int target = weekStart + offset;
                    if (target < 1 || target > daysInMonth)
                    {
                        continue;
                    }
                    int? shiftId = CellValue(employee.EmployeeId, target);
                    if (shiftId != null)
                    {
                        _weekClipboard[offset] = shiftId.Value;
                    }
                }
                Theme.ShowInfo("تم نسخ أسبوع الموظف '" + employee.FullNameAr + "' (" + _weekClipboard.Count + " يوم).");
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnCopyWeekClick");
                Theme.ShowError("حدث خطأ أثناء نسخ الأسبوع.");
            }
        }

        private void OnPasteWeekClick()
        {
            try
            {
                RequireLoadedMonth();
                if (_weekClipboard == null || _weekClipboard.Count == 0)
                {
                    Theme.ShowInfo("حافظة الأسابيع فارغة — انسخ أسبوعًا أولًا.");
                    return;
                }
                Employee employee = SelectedEmployee();
                if (employee == null)
                {
                    Theme.ShowInfo("اختر الموظف الهدف من الجدول أولًا.");
                    return;
                }
                int? day = SelectedDay();
                if (day == null)
                {
                    Theme.ShowInfo("اختر يومًا ضمن الأسبوع الهدف في الجدول أولًا.");
                    return;
                }
                int weekStart = WeekStartDay(day.Value);
                int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
                Dictionary<int, int> days = RowCells(employee.EmployeeId);
                foreach (KeyValuePair<int, int> pair in _weekClipboard)
                {
                    int target = weekStart + pair.Key;
                    if (target < 1 || target > daysInMonth)
                    {
                        continue;
                    }
                    if (!_data.Shifts.ContainsKey(pair.Value))
                    {
                        continue;
                    }
                    days[target] = pair.Value;
                }
                RefreshGridValues();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnPasteWeekClick");
                Theme.ShowError("حدث خطأ أثناء لصق الأسبوع.");
            }
        }

        /// <summary>Copies the previous month's grid by day number (not weekday).</summary>
        private void OnCopyPrevMonthClick()
        {
            try
            {
                RequireLoadedMonth();
                int prevMonth = _data.Month == 1 ? 12 : _data.Month - 1;
                int prevYear = _data.Month == 1 ? _data.Year - 1 : _data.Year;
                int? departmentId = MatchId(_cboDepartment, _departmentNames);
                int? sectionId = departmentId != null ? MatchId(_cboSection, _sectionNames) : null;
                MonthData previous = ScheduleBLL.LoadMonth(prevYear, prevMonth, departmentId, sectionId);

                int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
                int prevDaysInMonth = DateTime.DaysInMonth(prevYear, prevMonth);
                int dayLimit = Math.Min(daysInMonth, prevDaysInMonth);
                int copied = 0;
                foreach (Employee employee in _data.Employees)
                {
                    Dictionary<int, int> previousDays;
                    if (!previous.Cells.TryGetValue(employee.EmployeeId, out previousDays))
                    {
                        continue;
                    }
                    Dictionary<int, int> days = RowCells(employee.EmployeeId);
                    for (int day = 1; day <= dayLimit; day++)
                    {
                        int shiftId;
                        if (!previousDays.TryGetValue(day, out shiftId))
                        {
                            continue;
                        }
                        if (!_data.Shifts.ContainsKey(shiftId))
                        {
                            continue;
                        }
                        days[day] = shiftId;
                        copied++;
                    }
                }
                RefreshGridValues();
                Theme.ShowInfo("تم نسخ جدول " + prevYear + "-" + prevMonth + " (" + copied + " خانة) بنفس أرقام الأيام — احفظ للإثبات.");
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnCopyPrevMonthClick");
                Theme.ShowError("حدث خطأ أثناء نسخ الشهر السابق.");
            }
        }

        private void OnUndoClick()
        {
            try
            {
                RequireLoadedMonth();
                _cells = Clone(_snapshot);
                RefreshGridValues();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnUndoClick");
                Theme.ShowError("حدث خطأ أثناء التراجع.");
            }
        }

        private void OnLockClick()
        {
            try
            {
                RequireLoadedMonth();
                if (!Theme.Confirm("قفل شهر " + _data.Year + "-" + _data.Month +
                    " يمنع تعديل الجدول إلا بواسطة مسؤول النظام، وتُسجَّل العملية في سجل العمليات. هل تريد المتابعة؟"))
                {
                    return;
                }
                ScheduleBLL.LockMonth(_data.Year, _data.Month);
                Theme.ShowInfo("تم قفل الشهر " + _data.Year + "-" + _data.Month + ".");
                LoadCurrentMonth();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnLockClick");
                Theme.ShowError("حدث خطأ أثناء قفل الشهر.");
            }
        }

        private void OnUnlockClick()
        {
            try
            {
                RequireLoadedMonth();
                string reason = ReasonDialog.Show(this);
                if (reason == null)
                {
                    return;
                }
                ScheduleBLL.UnlockMonth(_data.Year, _data.Month, reason);
                Theme.ShowInfo("تم فتح الشهر " + _data.Year + "-" + _data.Month + ".");
                LoadCurrentMonth();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnUnlockClick");
                Theme.ShowError("حدث خطأ أثناء فتح الشهر.");
            }
        }
    }
}
