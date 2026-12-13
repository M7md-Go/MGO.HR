using System;
using System.Collections.Generic;
using HR.BLL.LeaveManagement;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the LV13 operations layer: the carry-forward cap math and
    /// key format, and the conflict-service constants that the leave request
    /// flow depends on. Every test exercises PURE helpers only - no database,
    /// no AppContext, identical results on Access and PostgreSQL.
    /// </summary>
    internal static class LeaveOpsTests
    {
        public static void RunAll()
        {
            TestRunner.Run("CF1: carry-forward - ApplyCap clamps every regime", TestApplyCap);
            TestRunner.Run("CF2: conflicts - severity/kind constants distinct and non-empty", TestConflictConstants);
            TestRunner.Run("CF3: carry-forward - per-type MaxDays key format", TestMaxDaysKeyFormat);
            TestRunner.Run("CF4: carry-forward - key constants stay distinct", TestKeyConstants);
        }

        private static void TestApplyCap()
        {
            // negative cap = uncapped: everything remaining moves
            Check.Equal(5m, CarryForwardBLL.ApplyCap(5m, -1m), "cap -1 with 5 remaining must carry 5");
            Check.Equal(123.5m, CarryForwardBLL.ApplyCap(123.5m, -1m), "cap -1 keeps fractions");
            // cap 0 = nothing carried (expired instead)
            Check.Equal(0m, CarryForwardBLL.ApplyCap(5m, 0m), "cap 0 must carry nothing");
            Check.Equal(0m, CarryForwardBLL.ApplyCap(0.25m, 0m), "cap 0 with a fraction must carry nothing");
            // normal capping
            Check.Equal(3m, CarryForwardBLL.ApplyCap(5m, 3m), "remaining 5 with cap 3 must carry 3");
            Check.Equal(2m, CarryForwardBLL.ApplyCap(2m, 5m), "remaining 2 with cap 5 must carry 2");
            Check.Equal(2.5m, CarryForwardBLL.ApplyCap(2.5m, 5m), "under the cap the fraction survives");
            // non-positive remaining carries nothing
            Check.Equal(0m, CarryForwardBLL.ApplyCap(0m, 5m), "zero remaining carries nothing");
            Check.Equal(0m, CarryForwardBLL.ApplyCap(-3m, 5m), "negative remaining carries nothing");
        }

        private static void TestConflictConstants()
        {
            // severities
            Check.Equal("Block", LeaveConflictBLL.SeverityBlock, "Block severity literal pinned");
            Check.Equal("Review", LeaveConflictBLL.SeverityReview, "Review severity literal pinned");
            Check.True(LeaveConflictBLL.SeverityBlock != LeaveConflictBLL.SeverityReview,
                "severities must stay distinct");
            // kinds: all five distinct, non-empty, stable literals
            Check.Equal("LeaveOverlap", LeaveConflictBLL.KindLeaveOverlap, "leave-overlap kind pinned");
            Check.Equal("Mission", LeaveConflictBLL.KindMission, "mission kind pinned");
            Check.Equal("Permission", LeaveConflictBLL.KindPermission, "permission kind pinned");
            Check.Equal("EmployeeStatus", LeaveConflictBLL.KindEmployeeStatus, "employee-status kind pinned");
            Check.Equal("Precondition", LeaveConflictBLL.KindPrecondition, "precondition kind pinned");
            List<string> kinds = new List<string>();
            kinds.Add(LeaveConflictBLL.KindLeaveOverlap);
            kinds.Add(LeaveConflictBLL.KindMission);
            kinds.Add(LeaveConflictBLL.KindPermission);
            kinds.Add(LeaveConflictBLL.KindEmployeeStatus);
            kinds.Add(LeaveConflictBLL.KindPrecondition);
            for (int i = 0; i < kinds.Count; i++)
            {
                Check.True(!string.IsNullOrEmpty(kinds[i]), "kind " + i + " must be non-empty");
                for (int j = i + 1; j < kinds.Count; j++)
                {
                    Check.True(kinds[i] != kinds[j],
                        "kinds " + kinds[i] + " and " + kinds[j] + " must stay distinct");
                }
            }
        }

        private static void TestMaxDaysKeyFormat()
        {
            Check.Equal("Leave.CarryForward.Annual.MaxDays", CarryForwardBLL.MaxDaysKey("Annual"),
                "the per-type cap key format is part of the settings contract");
            Check.Equal("Leave.CarryForward.Casual.MaxDays", CarryForwardBLL.MaxDaysKey("Casual"),
                "casual cap key format pinned");
            Check.Equal("Leave.CarryForward..MaxDays", CarryForwardBLL.MaxDaysKey(null),
                "a null code must not throw - empty segment");
            Check.True(CarryForwardBLL.MaxDaysKey("Annual").StartsWith(
                CarryForwardBLL.MaxDaysKeyPrefix, StringComparison.Ordinal),
                "the key must start with the declared prefix");
            Check.True(CarryForwardBLL.MaxDaysKey("Annual").EndsWith(
                CarryForwardBLL.MaxDaysKeySuffix, StringComparison.Ordinal),
                "the key must end with the declared suffix");
        }

        private static void TestKeyConstants()
        {
            string prefixPlusSuffix = CarryForwardBLL.MaxDaysKeyPrefix + CarryForwardBLL.MaxDaysKeySuffix;
            Check.True(CarryForwardBLL.ExpiryDaysKey != prefixPlusSuffix,
                "the expiry key must never collide with a type cap key");
            Check.True(CarryForwardBLL.ExpiryDaysKey.StartsWith(CarryForwardBLL.MaxDaysKeyPrefix,
                StringComparison.Ordinal), "the expiry key lives in the same settings family");
            Check.True(!string.IsNullOrEmpty(CarryForwardBLL.ExpiryDaysKey),
                "expiry key must be non-empty");
        }
    }
}
