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
    /// <summary>RosterCore actions of FrmMonthlySchedule (partial): rotation,
    /// coverage check, CSV export, approval workflow, printing.</summary>
    partial class FrmMonthlySchedule
    {
        // ---------------- RosterCore additions: rotation / coverage / CSV / approval ----------------

        private void OnRotateClick()
        {
            try
            {
                RequireLoadedMonth();
                Employee employee = SelectedEmployee();
                if (employee == null)
                {
                    Theme.ShowInfo("اختر موظفاً من الجدول أولاً.");
                    return;
                }
                string templateName = _cboTemplate.SelectedItem as string;
                if (string.IsNullOrWhiteSpace(templateName))
                {
                    Theme.ShowInfo("اختر نمطاً دورياً من القائمة أولاً.");
                    return;
                }
                List<KeyValuePair<string, int>> pattern = ScheduleBLL.RotationTemplateSpec(templateName);
                Dictionary<int, Dictionary<int, int>> generated = ScheduleBLL.ApplyRotation(
                    _data.Year, _data.Month, pattern, _data.Shifts, DefaultShiftId(), RestShiftId(), _holidayDays);
                Dictionary<int, int> days = RowCells(employee.EmployeeId);
                days.Clear();
                foreach (KeyValuePair<int, int> pair in generated[1])
                {
                    days[pair.Key] = pair.Value;
                }
                RefreshGridValues();
                Theme.ShowInfo("طُبِّق النمط الدوري '" + templateName + "' على " + employee.EmployeeCode + " — راجع ثم احفظ.");
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnRotateClick");
                Theme.ShowError("حدث خطأ أثناء تطبيق النمط الدوري.");
            }
        }

        /// <summary>Daily coverage map: workers / rest / unscheduled / total hours (in-memory).</summary>
        private void OnCoverageClick()
        {
            try
            {
                RequireLoadedMonth();
                int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
                DataGridView grid = new DataGridView();
                Theme.StyleGrid(grid);
                grid.Dock = DockStyle.Fill;
                grid.ReadOnly = true;
                grid.AllowUserToAddRows = false;
                grid.AllowUserToDeleteRows = false;
                grid.RowHeadersVisible = false;
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                grid.Columns.Add("day", "اليوم");
                grid.Columns.Add("workers", "عاملون");
                grid.Columns.Add("rest", "راحة");
                grid.Columns.Add("unscheduled", "غير مجدول");
                grid.Columns.Add("hours", "إجمالي الساعات");
                int target = SettingsBLL.GetInt("Sch.TargetMonthlyHours", 0);
                double monthHours = 0;
                for (int day = 1; day <= daysInMonth; day++)
                {
                    int workers = 0;
                    int rest = 0;
                    int unscheduled = _data.Employees.Count;
                    double dayHours = 0;
                    foreach (Employee employee in _data.Employees)
                    {
                        int? shiftId = CellValue(employee.EmployeeId, day);
                        Shift shift;
                        if (shiftId == null || !_data.Shifts.TryGetValue(shiftId.Value, out shift))
                        {
                            continue;
                        }
                        unscheduled--;
                        if (CategoryRest(shift))
                        {
                            rest++;
                        }
                        else
                        {
                            workers++;
                            dayHours += shift.DurationHrs ?? shift.NormalHours ?? 8f;
                        }
                    }
                    monthHours += dayHours;
                    int rowIndex = grid.Rows.Add();
                    DataGridViewRow row = grid.Rows[rowIndex];
                    row.Cells[0].Value = day + " " + ArabicDates.DayName(new DateTime(_data.Year, _data.Month, day).DayOfWeek);
                    row.Cells[1].Value = workers;
                    row.Cells[2].Value = rest;
                    row.Cells[3].Value = unscheduled;
                    row.Cells[4].Value = dayHours.ToString("0.#");
                }
                Form dialog = new Form();
                Theme.Apply(dialog);
                dialog.Text = "خريطة التغطية اليومية — " + _data.Year + "-" + _data.Month +
                    " (إجمالي الشهر " + monthHours.ToString("0.#") + " ساعة" +
                    (target > 0 ? " — الهدف " + target : "") + ")";
                dialog.ClientSize = new Size(560, 620);
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.Controls.Add(grid);
                dialog.ShowDialog(this);
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnCoverageClick");
                Theme.ShowError("حدث خطأ أثناء بناء خريطة التغطية.");
            }
        }

        /// <summary>CSV export with UTF-8 BOM so Excel opens Arabic correctly.</summary>
        private void OnCsvClick()
        {
            try
            {
                RequireLoadedMonth();
                using (SaveFileDialog dialog = new SaveFileDialog())
                {
                    dialog.Filter = "CSV (*.csv)|*.csv";
                    dialog.FileName = "Schedule_" + _data.Year + "-" + _data.Month.ToString("00") + ".csv";
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                    int daysInMonth = DateTime.DaysInMonth(_data.Year, _data.Month);
                    StringBuilder builder = new StringBuilder();
                    builder.Append("الكود,الاسم");
                    for (int day = 1; day <= daysInMonth; day++)
                    {
                        builder.Append(",").Append(day);
                    }
                    builder.Append("\r\n");
                    foreach (DataGridViewRow row in _grid.Rows)
                    {
                        Employee employee = row.Tag as Employee;
                        if (employee == null)
                        {
                            continue;
                        }
                        builder.Append(CsvField(employee.EmployeeCode)).Append(",");
                        builder.Append(CsvField(employee.FullNameAr));
                        for (int day = 1; day <= daysInMonth; day++)
                        {
                            int? shiftId = CellValue(employee.EmployeeId, day);
                            Shift shift;
                            string code = shiftId != null && _data.Shifts.TryGetValue(shiftId.Value, out shift)
                                ? shift.ShiftCode : "";
                            builder.Append(",").Append(CsvField(code));
                        }
                        builder.Append("\r\n");
                    }
                    System.IO.File.WriteAllText(dialog.FileName, builder.ToString(), new System.Text.UTF8Encoding(true));
                    Theme.ShowInfo("تم تصدير الجدول إلى:\n" + dialog.FileName);
                }
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnCsvClick");
                Theme.ShowError("حدث خطأ أثناء تصدير CSV.");
            }
        }

        private static string CsvField(string value)
        {
            if (value == null)
            {
                return "";
            }
            if (value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0 || value.IndexOf('\n') >= 0)
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }

        private void OnSubmitClick()
        {
            try
            {
                RequireLoadedMonth();
                if (!Theme.Confirm("إرسال جدول " + _data.Year + "-" + _data.Month + " للاعتماد؟" +
                    "\nستُفحص كل قواعد الجدول ولن يكون الإرسال ممكناً إلا لجدول صحيح."))
                {
                    return;
                }
                ScheduleBLL.SubmitForApproval(_data.Year, _data.Month);
                Theme.ShowInfo("أُرسل الجدول للاعتماد.");
                LoadCurrentMonth();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnSubmitClick");
                Theme.ShowError("حدث خطأ أثناء إرسال الجدول للاعتماد.");
            }
        }

        private void OnApproveFinalClick()
        {
            try
            {
                RequireLoadedMonth();
                if (!Theme.Confirm("اعتماد نهائي لجدول " + _data.Year + "-" + _data.Month + "؟" +
                    "\nسيُقفل الشهر وتصبح التعديلات اللاحقة عبر طلبات تعديل الورديات فقط."))
                {
                    return;
                }
                ScheduleBLL.ApproveMonth(_data.Year, _data.Month);
                Theme.ShowInfo("اعتُمد الجدول وقُفل الشهر.");
                LoadCurrentMonth();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnApproveFinalClick");
                Theme.ShowError("حدث خطأ أثناء اعتماد الجدول.");
            }
        }

        private void OnRejectFinalClick()
        {
            try
            {
                RequireLoadedMonth();
                string reason = ReasonDialog.Show(this, "سبب رفض الجدول",
                    "سبب الرفض (إلزامي — يُعرض على مُعدّ الجدول ويُسجَّل في سجل العمليات):", "رفض الجدول");
                if (reason == null)
                {
                    return;
                }
                ScheduleBLL.RejectMonth(_data.Year, _data.Month, reason);
                Theme.ShowInfo("رُفض الجدول وعاد إلى مسودة.");
                LoadCurrentMonth();
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnRejectFinalClick");
                Theme.ShowError("حدث خطأ أثناء رفض الجدول.");
            }
        }

        /// <summary>A3 print of the grid with the approval-chain boxes on the last page.</summary>
        private void OnPrintClick()
        {
            try
            {
                RequireLoadedMonth();
                string subtitle = "جدول " + _data.Year + "-" + _data.Month;
                try
                {
                    ScheduleStatusView status = ScheduleBLL.ScheduleStatus(_data.Year, _data.Month);
                    subtitle += " — الحالة: " + status.StatusAr;
                    if (!string.IsNullOrEmpty(status.RejectReason))
                    {
                        subtitle += " (سبب الرفض: " + status.RejectReason + ")";
                    }
                }
                catch (Exception statusUnexpected)
                {
                    Logger.LogError(statusUnexpected, "FrmMonthlySchedule.OnPrintClick.Status");
                }
                GridPrintHelper.PrintWithApprovals(_grid, "الجدول الشهري للورديات", subtitle,
                    new string[] { "مُعدّ الجدول", "مراجعة الموارد البشرية", "مدير الشؤون الإدارية", "المدير العام" });
            }
            catch (BusinessException expected)
            {
                Theme.ShowError(expected.Message);
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.OnPrintClick");
                Theme.ShowError("حدث خطأ أثناء تجهيز الطباعة.");
            }
        }

        /// <summary>Approval-state label text/color (never breaks the load flow).</summary>
        private void UpdateApprovalLabel()
        {
            try
            {
                ScheduleStatusView status = ScheduleBLL.ScheduleStatus(_data.Year, _data.Month);
                StringBuilder text = new StringBuilder("حالة الاعتماد: " + status.StatusAr);
                if (!string.IsNullOrEmpty(status.SubmittedByName) && status.SubmittedAt != null)
                {
                    text.Append(" — أرسله " + status.SubmittedByName + " في " + status.SubmittedAt.Value.ToString("yyyy-MM-dd HH:mm"));
                }
                if (!string.IsNullOrEmpty(status.ApprovedByName) && status.ApprovedAt != null)
                {
                    text.Append(" — اعتمده " + status.ApprovedByName + " في " + status.ApprovedAt.Value.ToString("yyyy-MM-dd HH:mm"));
                }
                if (!string.IsNullOrEmpty(status.RejectReason))
                {
                    text.Append(" — سبب الرفض: " + status.RejectReason);
                }
                _lblApproval.Text = text.ToString();
                if (status.Status == "Approved") { _lblApproval.ForeColor = Theme.StatusOk; }
                else if (status.Status == "Submitted") { _lblApproval.ForeColor = Theme.StatusWarn; }
                else if (status.Status == "Rejected") { _lblApproval.ForeColor = Theme.StatusBad; }
                else { _lblApproval.ForeColor = Theme.HeaderTextColor; }
            }
            catch (Exception unexpected)
            {
                Logger.LogError(unexpected, "FrmMonthlySchedule.UpdateApprovalLabel");
                _lblApproval.Text = "";
            }
        }
    }
}
