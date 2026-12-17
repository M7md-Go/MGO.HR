using System;
using System.Collections.Generic;
using HR.BLL.LeaveManagement;
using HR.Entities;
using HR.Helpers;

namespace HR.BLL
{
    /// <summary>
    /// Alerts center (read-only aggregation, no SQL in UI):
    /// pending leave requests, missions, overtime, attendance adjustments,
    /// hourly permissions, early returns, schedule-change requests, and
    /// fingerprint devices whose last sync is older than the configurable
    /// Alert.DeviceStaleDays window (0 = disabled). Each alert carries the
    /// module id to open on click; every source is permission-guarded at its
    /// own BLL so a user without the key simply sees no alert for it.
    /// </summary>
    public static class AlertsBLL
    {
        public const string DeviceStaleDaysKey = "Alert.DeviceStaleDays";
        public const int DeviceStaleDaysDefault = 3;

        public static List<AlertItem> Collect()
        {
            List<AlertItem> items = new List<AlertItem>();
            CollectPendingLeaves(items);
            CollectPendingMissions(items);
            CollectStaleDevices(items);
            CollectPendingScheduleChanges(items);
            CollectPendingOvertime(items);
            CollectPendingAdjustments(items);
            CollectPendingLeavePermissions(items);
            CollectPendingEarlyReturns(items);
            return items;
        }

        public static AlertSummary Summary()
        {
            List<AlertItem> items = Collect();
            AlertSummary summary = new AlertSummary();
            summary.Items = items;
            summary.Count = items.Count;
            return summary;
        }

        private static void CollectPendingLeaves(List<AlertItem> items)
        {
            try
            {
                List<LeaveRequestView> pending = LeaveBLL.Search(LeaveBLL.StatusPending, null, null, null);
                if (pending != null && pending.Count > 0)
                {
                    items.Add(Make("طلبات الإجازات",
                        "لديك " + pending.Count + " طلب إجازة بانتظار الاعتماد",
                        pending.Count > 10 ? "bad" : "warn", "leaves"));
                }
            }
catch (Exception error)
            {
                Logger.LogError(error, "AlertsBLL.CollectPendingLeaves"); // the source is skipped: alerts must never break the shell
            }
        }

        private static void CollectPendingMissions(List<AlertItem> items)
        {
            try
            {
                List<MissionView> pending = MissionBLL.Search(MissionBLL.StatusPending, null, null, null);
                if (pending != null && pending.Count > 0)
                {
                    items.Add(Make("المأموريات",
                        "لديك " + pending.Count + " مأمورية بانتظار الاعتماد",
                        pending.Count > 10 ? "bad" : "warn", "missions"));
                }
            }
catch (Exception error)
            {
                Logger.LogError(error, "AlertsBLL.CollectPendingMissions"); // the source is skipped: alerts must never break the shell
            }
        }

        private static void CollectStaleDevices(List<AlertItem> items)
        {
            try
            {
                int staleDays = SettingsBLL.GetInt(DeviceStaleDaysKey, DeviceStaleDaysDefault);
                if (staleDays <= 0)
                {
                    return; // 0 = monitoring disabled (Rule 36: configurable, not hardcoded)
                }
                DateTime threshold = DateTime.Now.AddDays(-staleDays);
                List<Device> devices = DeviceBLL.GetAll(false);
                int stale = 0;
                string firstName = null;
                foreach (Device device in devices)
                {
                    if (device.IsActive == false || !device.LastSync.HasValue || device.LastSync.Value > threshold)
                    {
                        continue;
                    }
                    stale++;
                    if (firstName == null)
                    {
                        firstName = device.DeviceName;
                    }
                }
                if (stale == 1)
                {
                    items.Add(Make("أجهزة البصمة",
                        "الجهاز «" + firstName + "» لم تتم مزامنته منذ " + staleDays + " يوم أو أكثر",
                        "bad", "devices"));
                }
                else if (stale > 1)
                {
                    items.Add(Make("أجهزة البصمة",
                        stale + " أجهزة بصمة لم تتم مزامنتها منذ " + staleDays + " يوم أو أكثر (أولها: " + firstName + ")",
                        "bad", "devices"));
                }
            }
catch (Exception error)
            {
                Logger.LogError(error, "AlertsBLL.CollectStaleDevices"); // the source is skipped: alerts must never break the shell
            }
        }

        private static void CollectPendingScheduleChanges(List<AlertItem> items)
        {
            try
            {
                List<ScheduleChangeRequest> pending = ScheduleChangeBLL.List(ScheduleChangeBLL.StatusPending);
                if (pending != null && pending.Count > 0)
                {
                    items.Add(Make("طلبات تعديل الورديات",
                        "لديك " + pending.Count + " طلب تعديل ورديات بانتظار الاعتماد",
                        pending.Count > 5 ? "bad" : "warn", "schedchanges"));
                }
            }
catch (Exception error)
            {
                Logger.LogError(error, "AlertsBLL.CollectPendingScheduleChanges"); // the source is skipped: alerts must never break the shell
            }
        }

        private static void CollectPendingOvertime(List<AlertItem> items)
        {
            try
            {
                List<OvertimeView> pending = OvertimeBLL.Search(null, null, null, OvertimeBLL.StatusPending);
                if (pending != null && pending.Count > 0)
                {
                    items.Add(Make("\u0627\u0644\u0639\u0645\u0644 \u0627\u0644\u0625\u0636\u0627\u0641\u064a",
                        "\u0644\u062f\u064a\u0643 " + pending.Count + " \u0633\u0627\u0639\u0629 \u0625\u0636\u0627\u0641\u064a\u0629 \u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0627\u0644\u0627\u0639\u062a\u0645\u0627\u062f",
                        pending.Count > 10 ? "bad" : "warn", "overtime"));
                }
            }
catch (Exception error)
            {
                Logger.LogError(error, "AlertsBLL.CollectPendingOvertime"); // the source is skipped: alerts must never break the shell
            }
        }

        private static void CollectPendingAdjustments(List<AlertItem> items)
        {
            try
            {
                List<AttendanceAdjustmentView> pending = AttendanceAdjustmentBLL.Browse(
                    AttendanceAdjustmentBLL.StatusPending, null, null, null);
                if (pending != null && pending.Count > 0)
                {
                    items.Add(Make("\u062a\u0635\u062d\u064a\u062d\u0627\u062a \u0627\u0644\u062d\u0636\u0648\u0631",
                        "\u0644\u062f\u064a\u0643 " + pending.Count + " \u062a\u0635\u062d\u064a\u062d \u062d\u0636\u0648\u0631 \u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0627\u0644\u0627\u0639\u062a\u0645\u0627\u062f",
                        pending.Count > 10 ? "bad" : "warn", "adjustments"));
                }
            }
catch (Exception error)
            {
                Logger.LogError(error, "AlertsBLL.CollectPendingAdjustments"); // the source is skipped: alerts must never break the shell
            }
        }

        private static void CollectPendingLeavePermissions(List<AlertItem> items)
        {
            try
            {
                List<LeavePermission> all = LeavePermissionBLL.List(null, null, null);
                int pending = 0;
                if (all != null)
                {
                    foreach (LeavePermission permission in all)
                    {
                        if (permission.Status == LeavePermissionBLL.StatusPending)
                        {
                            pending++;
                        }
                    }
                }
                if (pending > 0)
                {
                    items.Add(Make("\u0627\u0644\u0623\u0630\u0648\u0646\u0627\u062a \u0628\u0627\u0644\u0633\u0627\u0639\u0627\u062a",
                        "\u0644\u062f\u064a\u0643 " + pending + " \u0625\u0630\u0646 \u0628\u0627\u0644\u0633\u0627\u0639\u0627\u062a \u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0627\u0644\u0627\u0639\u062a\u0645\u0627\u062f",
                        pending > 10 ? "bad" : "warn", "leavepermissions"));
                }
            }
catch (Exception error)
            {
                Logger.LogError(error, "AlertsBLL.CollectPendingLeavePermissions"); // the source is skipped: alerts must never break the shell
            }
        }

        private static void CollectPendingEarlyReturns(List<AlertItem> items)
        {
            try
            {
                List<LeaveEarlyReturn> all = EarlyReturnBLL.List(null, null);
                int pending = 0;
                if (all != null)
                {
                    foreach (LeaveEarlyReturn record in all)
                    {
                        if (record.ApprovedBy == null)
                        {
                            pending++;
                        }
                    }
                }
                if (pending > 0)
                {
                    items.Add(Make("\u0627\u0644\u0639\u0648\u062f\u0629 \u0627\u0644\u0645\u0628\u0643\u0631\u0629",
                        "\u0644\u062f\u064a\u0643 " + pending + " \u0637\u0644\u0628 \u0639\u0648\u062f\u0629 \u0645\u0628\u0643\u0631\u0629 \u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0627\u0644\u0627\u0639\u062a\u0645\u0627\u062f",
                        pending > 10 ? "bad" : "warn", "leaves"));
                }
            }
catch (Exception error)
            {
                Logger.LogError(error, "AlertsBLL.CollectPendingEarlyReturns"); // the source is skipped: alerts must never break the shell
            }
        }

        private static AlertItem Make(string category, string message, string severity, string moduleId)
        {
            AlertItem item = new AlertItem();
            item.Category = category;
            item.Message = message;
            item.Severity = severity;
            item.ModuleId = moduleId;
            return item;
        }
    }
}
