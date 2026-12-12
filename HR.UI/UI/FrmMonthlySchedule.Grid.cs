using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using HR.BLL;
using HR.Entities;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>Grid surface of FrmMonthlySchedule (partial): column build,
    /// cell value refresh, hours tinting, cell editing and selection helpers.</summary>
    partial class FrmMonthlySchedule
    {
        /// <summary>Rebuilds all columns: code/name then one combo per day (rule 7).</summary>
        private void BindGrid()
        {
            _loadingGrid = true;
            try
            {
                _grid.Columns.Clear();
                _grid.Rows.Clear();

                DataGridViewTextBoxColumn codeColumn = new DataGridViewTextBoxColumn();
                codeColumn.Name = "code";
                codeColumn.HeaderText = "الكود";
                codeColumn.ReadOnly = true;
                codeColumn.Width = 70;
                codeColumn.Frozen = true;
                codeColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
                _grid.Columns.Add(codeColumn);

                DataGridViewTextBoxColumn nameColumn = new DataGridViewTextBoxColumn();
                nameColumn.Name = "name";
                nameColumn.HeaderText = "اسم الموظف";
                nameColumn.ReadOnly = true;
                nameColumn.Width = 190;
                nameColumn.Frozen = true;
                nameColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
                _grid.Columns.Add(nameColumn);

                int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
                List<Shift> options = new List<Shift>(_data.Shifts.Values);
                options.Sort(delegate(Shift a, Shift b)
                {
                    return string.Compare(a.ShiftCode, b.ShiftCode, StringComparison.Ordinal);
                });
                for (int day = 1; day <= daysInMonth; day++)
                {
                    DataGridViewComboBoxColumn dayColumn = new DataGridViewComboBoxColumn();
                    dayColumn.Name = "day" + day;
                    dayColumn.HeaderText = day + "\n" + ArabicDates.DayName(new DateTime(_data.Year, _data.Month, day).DayOfWeek);
                    dayColumn.DataSource = options;
                    dayColumn.DisplayMember = "ShiftCode";
                    dayColumn.ValueMember = "ShiftId";
                    dayColumn.ValueType = typeof(int);
                    dayColumn.Width = 52;
                    dayColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
                    dayColumn.HeaderCell.Style.WrapMode = DataGridViewTriState.True;
                    if (_restDays != null && _restDays.Contains(new DateTime(_data.Year, _data.Month, day).DayOfWeek))
                    {
                        dayColumn.HeaderCell.Style.BackColor = Theme.StatusWarn;
                    }
                    else if (_holidayDays != null && _holidayDays.Contains(day))
                    {
                        dayColumn.HeaderCell.Style.BackColor = Theme.StatusBad;
                    }
                    _grid.Columns.Add(dayColumn);
                }

                DataGridViewTextBoxColumn hoursColumn = new DataGridViewTextBoxColumn();
                hoursColumn.Name = "hours";
                hoursColumn.HeaderText = "ساعات الشهر";
                hoursColumn.ReadOnly = true;
                hoursColumn.Width = 90;
                hoursColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
                _grid.Columns.Add(hoursColumn);

                foreach (Employee employee in _data.Employees)
                {
                    int rowIndex = _grid.Rows.Add();
                    DataGridViewRow row = _grid.Rows[rowIndex];
                    row.Tag = employee;
                    row.Cells["code"].Value = employee.EmployeeCode;
                    row.Cells["name"].Value = employee.FullNameAr;
                }
                RefreshGridValues();
            }
            finally
            {
                _loadingGrid = false;
            }
        }

        /// <summary>Shift id stored for an employee/day, or null when empty or unknown shift.</summary>
        private int? CellValue(int employeeId, int day)
        {
            Dictionary<int, int> days;
            int shiftId;
            if (_cells.TryGetValue(employeeId, out days) && days.TryGetValue(day, out shiftId)
                && _data.Shifts.ContainsKey(shiftId))
            {
                return shiftId;
            }
            return null;
        }

        /// <summary>Rewrites every day cell from the in-memory map (paste/fill/undo).</summary>
        private void RefreshGridValues()
        {
            _loadingGrid = true;
            try
            {
                int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    Employee employee = row.Tag as Employee;
                    if (employee == null)
                    {
                        continue;
                    }
                    for (int day = 1; day <= daysInMonth; day++)
                    {
                        int? shiftId = CellValue(employee.EmployeeId, day);
                        row.Cells["day" + day].Value = shiftId != null ? (object)shiftId.Value : null;
                    }
                    UpdateHoursCell(row, employee.EmployeeId);
                }
            }
            finally
            {
                _loadingGrid = false;
            }
        }

        /// <summary>Monthly-hours cell: red below target, yellow above, green match;
        /// plain (no tint) when the target rule is disabled (0).</summary>
        private void UpdateHoursCell(DataGridViewRow row, int employeeId)
        {
            int target = SettingsBLL.GetInt("Sch.TargetMonthlyHours", 0);
            int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
            double total = 0;
            Dictionary<int, int> days;
            if (_cells.TryGetValue(employeeId, out days))
            {
                foreach (KeyValuePair<int, int> pair in days)
                {
                    Shift shift;
                    if (_data.Shifts.TryGetValue(pair.Value, out shift) && !CategoryRest(shift))
                    {
                        total += shift.DurationHrs ?? shift.NormalHours ?? 8f;
                    }
                }
            }
            DataGridViewCell cell = row.Cells["hours"];
            cell.Value = total.ToString("0.#") + (target > 0 ? " / " + target : "");
            if (target <= 0)
            {
                cell.Style.BackColor = Color.Empty;
                return;
            }
            if (total < target)
            {
                cell.Style.BackColor = Theme.StatusBad;
            }
            else if (total > target)
            {
                cell.Style.BackColor = Theme.StatusWarn;
            }
            else
            {
                cell.Style.BackColor = Theme.StatusOk;
            }
        }

        private void OnGridCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_loadingGrid || _data == null || e.RowIndex < 0 || e.ColumnIndex < 2)
            {
                return;
            }
            Employee employee = _grid.Rows[e.RowIndex].Tag as Employee;
            if (employee == null)
            {
                return;
            }
            int day;
            if (!int.TryParse(_grid.Columns[e.ColumnIndex].Name.Substring(3), out day))
            {
                return;
            }
            object raw = _grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
            if (raw is int)
            {
                RowCells(employee.EmployeeId)[day] = (int)raw;
            }
            else
            {
                Dictionary<int, int> days;
                if (_cells.TryGetValue(employee.EmployeeId, out days) && days.ContainsKey(day))
                {
                    days.Remove(day);
                }
            }
            UpdateHoursCell(_grid.Rows[e.RowIndex], employee.EmployeeId);
        }

        // ---------------- helpers ----------------

        private Employee SelectedEmployee()
        {
            if (_grid.CurrentRow == null)
            {
                return null;
            }
            return _grid.CurrentRow.Tag as Employee;
        }

        private int? SelectedDay()
        {
            if (_grid.CurrentCell == null)
            {
                return null;
            }
            int columnIndex = _grid.CurrentCell.ColumnIndex;
            if (columnIndex < 2)
            {
                return null;
            }
            int day;
            if (!int.TryParse(_grid.Columns[columnIndex].Name.Substring(3), out day))
            {
                return null;
            }
            return day;
        }

        private static bool CategoryRest(Shift shift)
        {
            return string.Equals(shift.CategoryCode, "Rest", StringComparison.Ordinal) ||
                   string.Equals(shift.ShiftCode, "FR", StringComparison.OrdinalIgnoreCase);
        }

        private int? RestShiftId()
        {
            foreach (Shift shift in _data.Shifts.Values)
            {
                if (CategoryRest(shift))
                {
                    return shift.ShiftId;
                }
            }
            return null;
        }
    }
}
