using System;
using System.Collections.Generic;
using System.Globalization;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL.LeaveManagement
{
    /// <summary>One conflict found by the central checker (rule 14).</summary>
    public class LeaveConflict
    {
        /// <summary>Stable machine kind (LeaveOverlap/Mission/Permission/
        /// EmployeeStatus/Precondition).</summary>
        public string Kind;
        /// <summary>"Block" (the operation must be refused) or "Review"
        /// (the authorized user may proceed after seeing the warning).</summary>
        public string Severity;
        /// <summary>Ready-to-show Arabic message.</summary>
        public string Message;
    }

    /// <summary>
    /// Central conflict service (master-prompt rules 14 and 16.1): ONE place
    /// classifies leave-vs-leave, leave-vs-mission, leave-vs-hourly-permission,
    /// leave-vs-employee-status and the pre-leave condition (rule 7.7). The
    /// distinction is Block (the BLL refuses - the UI is never the only guard)
    /// versus Review (a warning the authorized user may override; every
    /// override is written to the audit log). Read-only: no writes here.
    /// </summary>
    public static class LeaveConflictBLL
    {
        public const string SeverityBlock = "Block";
        public const string SeverityReview = "Review";

        public const string KindLeaveOverlap = "LeaveOverlap";
        public const string KindMission = "Mission";
        public const string KindPermission = "Permission";
        public const string KindEmployeeStatus = "EmployeeStatus";
        public const string KindPrecondition = "Precondition";

        /// <summary>Runs every check for one employee window. excludeLeaveId
        /// lets the edit flow skip the request being edited.</summary>
        public static List<LeaveConflict> Check(int employeeId, DateTime startDate,
            DateTime endDate, int? excludeLeaveId)
        {
            List<LeaveConflict> result = new List<LeaveConflict>();
            startDate = startDate.Date;
            endDate = endDate.Date;

            CheckEmployeeStatus(employeeId, startDate, result);
            // leave-vs-leave (rule 14): blocking - the same DAL check the
            // create flow has always used, now surfaced by the central service
            if (LeaveDAL.HasOverlappingRequests(employeeId, startDate, endDate, excludeLeaveId))
            {
                LeaveConflict conflict = new LeaveConflict();
                conflict.Kind = KindLeaveOverlap;
                conflict.Severity = SeverityBlock;
                conflict.Message = "\u064a\u0648\u062c\u062f \u0637\u0644\u0628 \u0625\u062c\u0627\u0632\u0629 \u0622\u062e\u0631 \u0645\u062a\u062f\u0627\u062e\u0644 \u0645\u0639 \u0646\u0641\u0633 \u0627\u0644\u0641\u062a\u0631\u0629 \u0644\u0647\u0630\u0627 \u0627\u0644\u0645\u0648\u0638\u0641 (\u062a\u0639\u0627\u0631\u0636 \u0645\u0627\u0646\u0639 \u2014 \u0642\u0627\u0639\u062f\u0629 14).";
                result.Add(conflict);
            }
            CheckMissions(employeeId, startDate, endDate, result);
            CheckPermissions(employeeId, startDate, endDate, result);
            CheckPrecondition(employeeId, startDate, result);
            return result;
        }

        /// <summary>Throws on any Block conflict; audit-logs every Review
        /// conflict so an override always leaves a documented trail
        /// (rule 7.7: the audit entry carries the user, date and warnings).</summary>
        public static void Enforce(List<LeaveConflict> conflicts, string auditAction)
        {
            if (conflicts == null)
            {
                return;
            }
            string blocks = null;
            string reviews = null;
            foreach (LeaveConflict conflict in conflicts)
            {
                if (conflict == null)
                {
                    continue;
                }
                if (string.Equals(conflict.Severity, SeverityBlock, StringComparison.Ordinal))
                {
                    blocks = blocks == null ? conflict.Message : blocks + "\n" + conflict.Message;
                }
                else
                {
                    reviews = reviews == null ? conflict.Message : reviews + " | " + conflict.Message;
                }
            }
            if (blocks != null)
            {
                throw new BusinessException(blocks);
            }
            if (reviews != null)
            {
                AuditBLL.Log(auditAction + ".ConflictReview", "LeaveRequests", null, null, reviews);
            }
        }

        /// <summary>Employee must exist, not be deleted, and the window must
        /// fall inside the employment period (rule 16.1 - employee state).</summary>
        private static void CheckEmployeeStatus(int employeeId, DateTime startDate,
            List<LeaveConflict> result)
        {
            Employee employee = EmployeeDAL.GetById(employeeId);
            if (employee == null)
            {
                Add(result, KindEmployeeStatus, SeverityBlock,
                    "\u0627\u0644\u0645\u0648\u0638\u0641 \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f.");
                return;
            }
            if (employee.IsDeleted == true)
            {
                Add(result, KindEmployeeStatus, SeverityBlock,
                    "\u0627\u0644\u0645\u0648\u0638\u0641 \u0645\u062d\u0630\u0648\u0641 \u2014 \u0644\u0627 \u064a\u0645\u0643\u0646 \u062a\u0633\u062c\u064a\u0644 \u0625\u062c\u0627\u0632\u0629 \u0644\u0647.");
            }
            else if (!string.IsNullOrEmpty(employee.Status) &&
                string.Equals(employee.Status, "Inactive", StringComparison.OrdinalIgnoreCase))
            {
                Add(result, KindEmployeeStatus, SeverityBlock,
                    "\u062d\u0627\u0644\u0629 \u0627\u0644\u0645\u0648\u0638\u0641 \u063a\u064a\u0631 \u0645\u0641\u0639\u0651\u0627\u0644\u0629 (" + employee.Status + ") \u2014 \u0644\u0627 \u064a\u0645\u0643\u0646 \u062a\u0633\u062c\u064a\u0644 \u0625\u062c\u0627\u0632\u0629.");
            }
            if (employee.EndDate != null && employee.EndDate.Value.Date < startDate)
            {
                Add(result, KindEmployeeStatus, SeverityBlock,
                    "\u062a\u0627\u0631\u064a\u062e \u0646\u0647\u0627\u064a\u0629 \u062e\u062f\u0645\u0629 \u0627\u0644\u0645\u0648\u0638\u0641 (" +
                    employee.EndDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                    ") \u0642\u0628\u0644 \u0628\u062f\u0627\u064a\u0629 \u0627\u0644\u0625\u062c\u0627\u0632\u0629.");
            }
        }

        /// <summary>Approved missions overlapping the window are a REVIEW
        /// conflict (rule 14): the two documents may legitimately coexist in
        /// some policies, so the decision stays with the authorized approver.</summary>
        private static void CheckMissions(int employeeId, DateTime startDate,
            DateTime endDate, List<LeaveConflict> result)
        {
            List<MissionView> missions = MissionDAL.Search("Approved", employeeId,
                startDate, endDate, 500);
            foreach (MissionView mission in missions)
            {
                if (mission == null || mission.StartDate == null || mission.EndDate == null)
                {
                    continue;
                }
                if (mission.EndDate.Value.Date >= startDate && mission.StartDate.Value.Date <= endDate)
                {
                    Add(result, KindMission, SeverityReview,
                        "\u062a\u062f\u0627\u062e\u0644 \u0645\u0639 \u0645\u0623\u0645\u0648\u0631\u064a\u0629 \u0645\u0639\u062a\u0645\u062f\u0629 \u0645\u0646 " +
                        mission.StartDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                        " \u0625\u0644\u0649 " + mission.EndDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                        " (\u0631\u0642\u0645: " + mission.MissionId + ") \u2014 \u064a\u062d\u062a\u0627\u062c \u0644\u0645\u0631\u0627\u062c\u0639\u0629.");
                }
            }
        }

        /// <summary>Hourly permissions registered inside the window are a
        /// REVIEW conflict (rule 14): a permission on a leave day usually
        /// means the permission should be cancelled.</summary>
        private static void CheckPermissions(int employeeId, DateTime startDate,
            DateTime endDate, List<LeaveConflict> result)
        {
            List<LeavePermission> permissions = LeavePermissionDAL.List(employeeId,
                startDate, endDate, 500);
            foreach (LeavePermission permission in permissions)
            {
                if (permission == null || permission.PermissionDate == null)
                {
                    continue;
                }
                string status = permission.Status ?? "";
                if (string.Equals(status, LeavePermissionBLL.StatusRejected, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                Add(result, KindPermission, SeverityReview,
                    "\u0625\u0630\u0646 \u0628\u0627\u0644\u0633\u0627\u0639\u0627\u062a \u0645\u0633\u062c\u0651\u0644 \u0628\u062a\u0627\u0631\u064a\u062e " +
                    permission.PermissionDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                    " (" + status + ") \u062f\u0627\u062e\u0644 \u0641\u062a\u0631\u0629 \u0627\u0644\u0625\u062c\u0627\u0632\u0629 \u2014 \u0631\u0627\u062c\u0639 \u0627\u0644\u0625\u0630\u0646.");
            }
        }

        /// <summary>Rule 7.7: the day before an ordinary leave should carry
        /// actual attendance or an approved mission; an immediately-prior
        /// leave is a warning. Everything here is REVIEW - the engine never
        /// hard-blocks on it (the rule allows an authorized override and a
        /// future start date naturally has no attendance yet).</summary>
        private static void CheckPrecondition(int employeeId, DateTime startDate,
            List<LeaveConflict> result)
        {
            DateTime previous = startDate.AddDays(-1);
            List<LeaveRequestView> previousLeaves = LeaveDAL.SearchRequests(null,
                employeeId, previous, previous, 50);
            foreach (LeaveRequestView view in previousLeaves)
            {
                if (view == null)
                {
                    continue;
                }
                string status = view.Status ?? "";
                if (status != "Approved" && status != LeaveWorkflowBLL.StatusPosted &&
                    status != "Pending")
                {
                    continue;
                }
                Add(result, KindPrecondition, SeverityReview,
                    "\u0627\u0644\u064a\u0648\u0645 \u0627\u0644\u0633\u0627\u0628\u0642 \u0645\u0628\u0627\u0634\u0631\u0629 \u0625\u062c\u0627\u0632\u0629 \u0623\u062e\u0631\u0649 (" + view.TypeName +
                    ")\u060c \u0648\u064a\u064f\u0641\u0636\u0651\u0644 \u0623\u0646 \u062a\u0633\u0628\u0642 \u0627\u0644\u0625\u062c\u0627\u0632\u0629 \u0627\u0644\u0627\u0639\u062a\u064a\u0627\u062f\u064a\u0629 \u062d\u0636\u0648\u0631 \u0641\u0639\u0644\u064a \u0623\u0648 \u0645\u0623\u0645\u0648\u0631\u064a\u0629 \u2014 \u062a\u062d\u0630\u064a\u0631 (\u0642\u0627\u0639\u062f\u0629 7.7).");
                return; // one clear warning is enough
            }
            List<MissionView> previousMissions = MissionDAL.Search("Approved",
                employeeId, previous, previous, 10);
            if (previousMissions.Count > 0)
            {
                return; // an approved mission covers the pre-leave condition
            }
            List<AttendanceView> previousAttendance = AttendanceDAL.Browse(previous,
                previous, employeeId, null, 10);
            if (previousAttendance.Count == 0)
            {
                Add(result, KindPrecondition, SeverityReview,
                    "\u0644\u0627 \u064a\u0648\u062c\u062f \u062d\u0636\u0648\u0631 \u0641\u0639\u0644\u064a \u0623\u0648 \u0645\u0623\u0645\u0648\u0631\u064a\u0629 \u0645\u0639\u062a\u0645\u062f\u0629 \u0642\u0628\u0644 \u0628\u062f\u0627\u064a\u0629 \u0627\u0644\u0625\u062c\u0627\u0632\u0629 \u2014 \u062a\u062d\u0642\u0642 \u0645\u0646 \u062d\u0627\u0644\u0629 \u0627\u0644\u0645\u0648\u0638\u0641 \u0642\u0628\u0644 \u0627\u0644\u0645\u062a\u0627\u0628\u0639\u0629 (\u0642\u0627\u0639\u062f\u0629 7.7).");
            }
        }

        private static void Add(List<LeaveConflict> result, string kind,
            string severity, string message)
        {
            LeaveConflict conflict = new LeaveConflict();
            conflict.Kind = kind;
            conflict.Severity = severity;
            conflict.Message = message;
            result.Add(conflict);
        }
    }
}
