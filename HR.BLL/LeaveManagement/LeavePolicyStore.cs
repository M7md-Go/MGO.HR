using System;
using System.Globalization;
using HR.BLL.LeaveEngine;
using HR.DAL;
using HR.Entities;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL.LeaveManagement
{
    /// <summary>
    /// Storage and serialization of leave policies (rule 22.1). The policy is
    /// serialized as stable "Key=Value" lines (no external JSON libraries) so
    /// a snapshot stored with a request in LeaveRequests.PolicySnapshot can be
    /// parsed back years later and re-evaluated exactly. Changing a policy
    /// never re-applies it to historical requests - each request keeps its own
    /// snapshot (strict rule 12).
    /// </summary>
    public static class LeavePolicyStore
    {
        /// <summary>Serializes every policy field into "Key=Value" lines.</summary>
        public static string Serialize(LeavePolicy policy)
        {
            if (policy == null)
            {
                policy = new LeavePolicy();
            }
            return string.Join(Environment.NewLine, new string[]
            {
                "OrdinaryHolidayExcluded=" + (policy.OrdinaryHolidayExcluded ? "1" : "0"),
                "OrdinaryRejectShiftedRest=" + (policy.OrdinaryRejectShiftedRest ? "1" : "0"),
                "OrdinaryRounding=" + policy.OrdinaryRounding,
                "CasualMaxDays=" + policy.CasualMaxDays.ToString(CultureInfo.InvariantCulture),
                "CasualRounding=" + policy.CasualRounding,
                "SickCycleDays=" + policy.SickCycleDays.ToString(CultureInfo.InvariantCulture),
                "SickCycleYears=" + policy.SickCycleYears.ToString(CultureInfo.InvariantCulture),
                "SickSlab1Days=" + policy.SickSlab1Days.ToString(CultureInfo.InvariantCulture),
                "SickSlab2Days=" + policy.SickSlab2Days.ToString(CultureInfo.InvariantCulture),
                "SickSlab1PayPct=" + policy.SickSlab1PayPct.ToString(CultureInfo.InvariantCulture),
                "SickSlab2PayPct=" + policy.SickSlab2PayPct.ToString(CultureInfo.InvariantCulture),
                "SickSlab3PayPctUnderFifty=" + policy.SickSlab3PayPctUnderFifty.ToString(CultureInfo.InvariantCulture),
                "SickSlab3PayPctFiftyPlus=" + policy.SickSlab3PayPctFiftyPlus.ToString(CultureInfo.InvariantCulture),
                "SickAgeLimitYears=" + policy.SickAgeLimitYears.ToString(CultureInfo.InvariantCulture),
                "MaternityMonths=" + policy.MaternityMonths.ToString(CultureInfo.InvariantCulture),
                "MaternityMaxUses=" + policy.MaternityMaxUses.ToString(CultureInfo.InvariantCulture),
                "ChildcareMaxMonths=" + policy.ChildcareMaxMonths.ToString(CultureInfo.InvariantCulture),
                "ChildcareCumulativeMonths=" + policy.ChildcareCumulativeMonths.ToString(CultureInfo.InvariantCulture),
                "HajjDays=" + policy.HajjDays.ToString(CultureInfo.InvariantCulture),
                "HajjMaxUses=" + policy.HajjMaxUses.ToString(CultureInfo.InvariantCulture),
                "PartTimeDefaultRatio=" + policy.PartTimeDefaultRatio.ToString(CultureInfo.InvariantCulture),
                "PermissionMaxPerMonth=" + policy.PermissionMaxPerMonth.ToString(CultureInfo.InvariantCulture),
                "PermissionMinHours=" + policy.PermissionMinHours.ToString(CultureInfo.InvariantCulture),
                "PermissionMaxHours=" + policy.PermissionMaxHours.ToString(CultureInfo.InvariantCulture),
                "PermissionHoursPerDay=" + policy.PermissionHoursPerDay.ToString(CultureInfo.InvariantCulture),
                "PermissionModeA=" + (policy.PermissionModeA ? "1" : "0"),
                "PermissionAllowExceedWithPrivilege=" + (policy.PermissionAllowExceedWithPrivilege ? "1" : "0"),
                "CarryForwardMaxDays=" + policy.CarryForwardMaxDays.ToString(CultureInfo.InvariantCulture),
                "CarryForwardAllowed=" + (policy.CarryForwardAllowed ? "1" : "0")
            });
        }

        /// <summary>
        /// Parses "Key=Value" lines back into a policy. Unknown keys and
        /// unparsable values are ignored (the field keeps its default) so an
        /// older snapshot always loads into a newer application and vice versa.
        /// </summary>
        public static LeavePolicy Parse(string text)
        {
            LeavePolicy policy = new LeavePolicy();
            if (string.IsNullOrEmpty(text))
            {
                return policy;
            }
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                Apply(policy, key, value);
            }
            return policy;
        }

        private static void Apply(LeavePolicy policy, string key, string value)
        {
            decimal number;
            int integer;
            bool flag = value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
            switch (key)
            {
                case "OrdinaryHolidayExcluded": policy.OrdinaryHolidayExcluded = flag; break;
                case "OrdinaryRejectShiftedRest": policy.OrdinaryRejectShiftedRest = flag; break;
                case "OrdinaryRounding": policy.OrdinaryRounding = ParseRounding(value, policy.OrdinaryRounding); break;
                case "CasualMaxDays": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.CasualMaxDays = number; } break;
                case "CasualRounding": policy.CasualRounding = ParseRounding(value, policy.CasualRounding); break;
                case "SickCycleDays": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.SickCycleDays = integer; } break;
                case "SickCycleYears": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.SickCycleYears = integer; } break;
                case "SickSlab1Days": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.SickSlab1Days = integer; } break;
                case "SickSlab2Days": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.SickSlab2Days = integer; } break;
                case "SickSlab1PayPct": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.SickSlab1PayPct = number; } break;
                case "SickSlab2PayPct": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.SickSlab2PayPct = number; } break;
                case "SickSlab3PayPctUnderFifty": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.SickSlab3PayPctUnderFifty = number; } break;
                case "SickSlab3PayPctFiftyPlus": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.SickSlab3PayPctFiftyPlus = number; } break;
                case "SickAgeLimitYears": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.SickAgeLimitYears = integer; } break;
                case "MaternityMonths": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.MaternityMonths = integer; } break;
                case "MaternityMaxUses": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.MaternityMaxUses = integer; } break;
                case "ChildcareMaxMonths": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.ChildcareMaxMonths = integer; } break;
                case "ChildcareCumulativeMonths": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.ChildcareCumulativeMonths = integer; } break;
                case "HajjDays": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.HajjDays = integer; } break;
                case "HajjMaxUses": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.HajjMaxUses = integer; } break;
                case "PartTimeDefaultRatio": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.PartTimeDefaultRatio = number; } break;
                case "PermissionMaxPerMonth": if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out integer)) { policy.PermissionMaxPerMonth = integer; } break;
                case "PermissionMinHours": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.PermissionMinHours = number; } break;
                case "PermissionMaxHours": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.PermissionMaxHours = number; } break;
                case "PermissionHoursPerDay": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.PermissionHoursPerDay = number; } break;
                case "PermissionModeA": policy.PermissionModeA = flag; break;
                case "PermissionAllowExceedWithPrivilege": policy.PermissionAllowExceedWithPrivilege = flag; break;
                case "CarryForwardMaxDays": if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) { policy.CarryForwardMaxDays = number; } break;
                case "CarryForwardAllowed": policy.CarryForwardAllowed = flag; break;
            }
        }

        private static DayRounding ParseRounding(string value, DayRounding fallback)
        {
            try
            {
                return (DayRounding)Enum.Parse(typeof(DayRounding), value, true);
            }
            catch (Exception)
            {
                return fallback;
            }
        }

        /// <summary>Persists a new policy version (audited, permission-guarded).</summary>
        public static int SaveVersion(string versionCode, DateTime? effectiveFrom,
            LeavePolicy policy, string notes)
        {
            AppContext.RequirePermission("Leaves.Policy");
            LeavePolicyVersionRecord record = new LeavePolicyVersionRecord();
            record.VersionCode = versionCode;
            record.EffectiveFrom = effectiveFrom;
            record.PolicyText = Serialize(policy);
            record.CreatedBy = AppContext.CurrentUser == null ? (int?)null : AppContext.CurrentUser.UserId;
            record.Notes = notes;
            int versionId = LeavePolicyVersionDAL.Insert(record);
            AuditBLL.Log("Leave.PolicyVersion", "LeavePolicyVersions", versionId.ToString(),
                null, "Version=" + versionCode);
            return versionId;
        }
    }
}
