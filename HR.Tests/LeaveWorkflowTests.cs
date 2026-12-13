using System;
using System.Collections.Generic;
using System.Globalization;
using HR.BLL;
using HR.BLL.LeaveEngine;
using HR.BLL.LeaveManagement;
using HR.Entities;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for LV phase 2 (leave-engine completion): the Posted workflow
    /// state machine, the ledger balance math, the policy snapshot store,
    /// part-time period mapping, the hourly-permission bounds and the
    /// early-return refund math. Every test here exercises PURE helpers only -
    /// no database, no AppContext, identical results on Access and PostgreSQL.
    /// </summary>
    internal static class LeaveWorkflowTests
    {
        public static void RunAll()
        {
            TestRunner.Run("LW1: workflow - only Approved may be posted", TestCanPostStateMachine);
            TestRunner.Run("LW2: ledger - balance-after math and signed amounts", TestBalanceAfterMath);
            TestRunner.Run("LW3: policy - serialize/parse round-trips every field", TestPolicyRoundTrip);
            TestRunner.Run("LW4: policy - snapshot is deterministic", TestPolicySnapshotDeterminism);
            TestRunner.Run("LW5: policy - parse tolerates unknown keys and line endings", TestPolicyParseTolerance);
            TestRunner.Run("LW6: part-time - periods map and clamp into the fiscal window", TestPartTimeToEntitlementPeriods);
            TestRunner.Run("LW7: permissions - 1-2h bounds validated in the BLL", TestPermissionValidateBounds);
            TestRunner.Run("LW8: early return - refund = posted minus used, never negative", TestEarlyReturnRefundedDays);
            TestRunner.Run("LW9: workflow - entry-kind constants stay distinct and non-empty", TestEntryKindConstants);
            TestRunner.Run("LW10: workflow - full state-transition matrix", TestStateTransitionMatrix);
            TestRunner.Run("LW11: workflow - status constants stay the stored DB literals", TestStatusConstantsAreDbLiterals);
            TestRunner.Run("LW12: ledger - cancel reverse entry restores the balance exactly", TestCancelReverseRoundTrip);
            TestRunner.Run("LW13: long leave - calendar-day span rule", TestLongLeaveCalendarDays);
            TestRunner.Run("LW14: fiscal - the single end-of-year rule", TestFiscalEndRule);
        }

        /// <summary>The complete phase-4 regression matrix: for every stored
        /// status (plus the hostile null/empty inputs) exactly one decision
        /// must be legal. Any change to the lifecycle must update this table
        /// consciously, not silently.</summary>
        private static void TestStateTransitionMatrix()
        {
            string[] statuses = new string[]
            {
                LeaveWorkflowBLL.StatusPending,
                LeaveWorkflowBLL.StatusApproved,
                LeaveWorkflowBLL.StatusRejected,
                LeaveWorkflowBLL.StatusPosted,
                LeaveWorkflowBLL.StatusCancelled,
                null,
                ""
            };
            foreach (string status in statuses)
            {
                bool post = status == LeaveWorkflowBLL.StatusApproved;
                bool decide = status == LeaveWorkflowBLL.StatusPending;
                bool cancel = status == LeaveWorkflowBLL.StatusPosted;
                Check.Equal(post, LeaveWorkflowBLL.CanPost(status), "CanPost(" + status + ")");
                Check.Equal(decide, LeaveWorkflowBLL.CanApprove(status), "CanApprove(" + status + ")");
                Check.Equal(decide, LeaveWorkflowBLL.CanReject(status), "CanReject(" + status + ")");
                Check.Equal(cancel, LeaveWorkflowBLL.CanCancelPosted(status), "CanCancelPosted(" + status + ")");
            }
            // Posted is terminal for decisions: an approved-and-posted request
            // can never go back to Pending through any public path.
            Check.True(!LeaveWorkflowBLL.CanApprove(LeaveWorkflowBLL.StatusPosted), "Posted cannot be re-approved");
            Check.True(!LeaveWorkflowBLL.CanPost(LeaveWorkflowBLL.StatusCancelled), "Cancelled cannot be re-posted");
        }

        /// <summary>The long-leave duration label counts calendar days with
        /// both ends inclusive (phase 6 UI6b - the rule moved from
        /// FrmLongLeaves into LongLeaveBLL); validation itself stays
        /// month-based, this only pins the display counting rule.</summary>
        private static void TestLongLeaveCalendarDays()
        {
            DateTime from = new DateTime(2026, 3, 1);
            DateTime to = new DateTime(2026, 3, 10);
            Check.Equal(10, LongLeaveBLL.CalendarDays(from, to), "ten calendar days inclusive");
            Check.Equal(1, LongLeaveBLL.CalendarDays(from, from), "single day counts as one");
            Check.Equal(2, LongLeaveBLL.CalendarDays(from, from.AddDays(1)), "two adjacent days");
            Check.Equal(31, LongLeaveBLL.CalendarDays(new DateTime(2026, 1, 1), new DateTime(2026, 1, 31)), "full January");
            Check.Equal(366, LongLeaveBLL.CalendarDays(new DateTime(2028, 1, 1), new DateTime(2028, 12, 31)), "leap year 2028");
        }

        /// <summary>The fiscal-year END rule is now single-sourced in
        /// LeaveBLL (phase 6 UI6e - "next fiscal start minus one day" used to
        /// be computed inline in PartTimeBLL, FrmFiscalYears, FrmLeaveBalances
        /// and FrmReports). The pure core is pinned here: default 07-01
        /// configuration gives fiscal 2025 = 2025-07-01 through 2026-06-30,
        /// and end+1 always equals the next start whatever the configured
        /// month/day (including Dec-31 edge).</summary>
        private static void TestFiscalEndRule()
        {
            DateTime start2025 = new DateTime(2025, 7, 1);
            Check.Equal(new DateTime(2026, 6, 30), LeaveBLL.FiscalEndFromStart(start2025), "default 07-01: fiscal 2025 ends 2026-06-30");
            Check.Equal(LeaveBLL.FiscalEndFromStart(start2025), start2025.AddYears(1).AddDays(-1), "end is exactly one day before the next anniversary");
            Check.Equal(new DateTime(2027, 6, 30), LeaveBLL.FiscalEndFromStart(new DateTime(2026, 7, 1)), "next fiscal year ends 2027-06-30");
            Check.Equal(new DateTime(2026, 12, 30), LeaveBLL.FiscalEndFromStart(new DateTime(2025, 12, 31)), "Dec-31 configuration ends Dec-30 next year");
            DateTime jan1 = new DateTime(2030, 1, 1);
            Check.Equal(new DateTime(2030, 12, 31), LeaveBLL.FiscalEndFromStart(jan1), "calendar-year configuration ends Dec-31");
        }

        private static void TestStatusConstantsAreDbLiterals()
        {
            // the status strings are persisted verbatim in LeaveRequests.Status;
            // renaming them silently would orphan every stored row - pinned here
            Check.Equal("Pending", LeaveWorkflowBLL.StatusPending, "Pending literal");
            Check.Equal("Approved", LeaveWorkflowBLL.StatusApproved, "Approved literal");
            Check.Equal("Rejected", LeaveWorkflowBLL.StatusRejected, "Rejected literal");
            Check.Equal("Posted", LeaveWorkflowBLL.StatusPosted, "Posted literal");
            Check.Equal("Cancelled", LeaveWorkflowBLL.StatusCancelled, "Cancelled literal");
            Check.Equal("LeaveDeduction", LeaveWorkflowBLL.EntryDeduction, "deduction kind literal");
            Check.Equal("LeaveCancellation", LeaveWorkflowBLL.EntryCancellation, "cancellation kind literal");
        }

        private static void TestCancelReverseRoundTrip()
        {
            // posting deducts -d, cancelling writes +d: the pair must be an
            // exact no-op on the balance for integral and fractional days
            decimal[] days = new decimal[] { 1m, 5m, 8m, 0.5m, 2.5m, 7.25m };
            foreach (decimal d in days)
            {
                decimal available = 21m;
                decimal afterPost = LeaveWorkflowBLL.BalanceAfter(available, -d);
                decimal afterCancel = LeaveWorkflowBLL.BalanceAfter(afterPost, d);
                Check.Equal(available, afterCancel, "reverse round-trip for " + d.ToString(CultureInfo.InvariantCulture));
            }
        }

        private static void TestCanPostStateMachine()
        {
            Check.True(LeaveWorkflowBLL.CanPost(LeaveWorkflowBLL.StatusApproved), "Approved must be postable");
            Check.True(!LeaveWorkflowBLL.CanPost(LeaveWorkflowBLL.StatusPending), "Pending must not be postable");
            Check.True(!LeaveWorkflowBLL.CanPost(LeaveWorkflowBLL.StatusRejected), "Rejected must not be postable");
            Check.True(!LeaveWorkflowBLL.CanPost(LeaveWorkflowBLL.StatusPosted), "Posted must not be postable again (no double deduction)");
            Check.True(!LeaveWorkflowBLL.CanPost(LeaveWorkflowBLL.StatusCancelled), "Cancelled must not be postable");
            Check.True(!LeaveWorkflowBLL.CanPost(null), "null status must not be postable");
            Check.True(!LeaveWorkflowBLL.CanPost(""), "empty status must not be postable");
        }

        private static void TestBalanceAfterMath()
        {
            // deduction: amount is negative, balance decreases
            Check.Equal(7m, LeaveWorkflowBLL.BalanceAfter(10m, -3m), "10 - 3 must equal 7");
            // cancellation reverse entry: positive amount restores the balance
            Check.Equal(10m, LeaveWorkflowBLL.BalanceAfter(7m, 3m), "7 + 3 must equal 10");
            // null balance-before is treated as zero (first movement on a fresh employee)
            Check.Equal(-2m, LeaveWorkflowBLL.BalanceAfter(null, -2m), "null before + (-2) must equal -2");
            Check.Equal(2m, LeaveWorkflowBLL.BalanceAfter(null, 2m), "null before + 2 must equal 2");
            // zero-amount movements (informational rows) keep the balance
            Check.Equal(5m, LeaveWorkflowBLL.BalanceAfter(5m, 0m), "zero amount must keep the balance");
            // fractional days (rule 6.4 keeps fractions by default)
            Check.Equal(1.5m, LeaveWorkflowBLL.BalanceAfter(2m, -0.5m), "fractional deduction must be exact");
        }

        private static LeavePolicy BuildNonDefaultPolicy()
        {
            LeavePolicy policy = new LeavePolicy();
            policy.OrdinaryHolidayExcluded = false;
            policy.OrdinaryRejectShiftedRest = false;
            policy.OrdinaryRounding = DayRounding.NearestHalf;
            policy.CasualMaxDays = 3m;
            policy.CasualRounding = DayRounding.Ceiling;
            policy.SickCycleDays = 300;
            policy.SickCycleYears = 2;
            policy.SickSlab1Days = 60;
            policy.SickSlab2Days = 60;
            policy.SickSlab1PayPct = 90m;
            policy.SickSlab2PayPct = 70m;
            policy.SickSlab3PayPctUnderFifty = 40m;
            policy.SickSlab3PayPctFiftyPlus = 80m;
            policy.SickAgeLimitYears = 45;
            policy.MaternityMonths = 5;
            policy.MaternityMaxUses = 2;
            policy.ChildcareMaxMonths = 18;
            policy.ChildcareCumulativeMonths = 60;
            policy.HajjDays = 25;
            policy.HajjMaxUses = 1;
            policy.PartTimeDefaultRatio = 0.5m;
            policy.PermissionMaxPerMonth = 4;
            policy.PermissionMinHours = 1m;
            policy.PermissionMaxHours = 2m;
            policy.PermissionHoursPerDay = 8m;
            policy.PermissionModeA = true;
            policy.PermissionAllowExceedWithPrivilege = true;
            policy.CarryForwardMaxDays = 15m;
            policy.CarryForwardAllowed = true;
            return policy;
        }

        private static void TestPolicyRoundTrip()
        {
            LeavePolicy original = BuildNonDefaultPolicy();
            string text = LeavePolicyStore.Serialize(original);
            Check.True(text.IndexOf("CasualMaxDays=3", StringComparison.Ordinal) >= 0, "snapshot must contain the casual max line");
            Check.True(text.IndexOf("PermissionModeA=1", StringComparison.Ordinal) >= 0, "snapshot must contain the permission mode line");

            LeavePolicy parsed = LeavePolicyStore.Parse(text);
            Check.Equal(original.OrdinaryHolidayExcluded, parsed.OrdinaryHolidayExcluded, "OrdinaryHolidayExcluded round-trip");
            Check.Equal(original.OrdinaryRejectShiftedRest, parsed.OrdinaryRejectShiftedRest, "OrdinaryRejectShiftedRest round-trip");
            Check.Equal(original.OrdinaryRounding, parsed.OrdinaryRounding, "OrdinaryRounding round-trip");
            Check.Equal(original.CasualMaxDays, parsed.CasualMaxDays, "CasualMaxDays round-trip");
            Check.Equal(original.CasualRounding, parsed.CasualRounding, "CasualRounding round-trip");
            Check.Equal(original.SickCycleDays, parsed.SickCycleDays, "SickCycleDays round-trip");
            Check.Equal(original.SickCycleYears, parsed.SickCycleYears, "SickCycleYears round-trip");
            Check.Equal(original.SickSlab1Days, parsed.SickSlab1Days, "SickSlab1Days round-trip");
            Check.Equal(original.SickSlab2Days, parsed.SickSlab2Days, "SickSlab2Days round-trip");
            Check.Equal(original.SickSlab1PayPct, parsed.SickSlab1PayPct, "SickSlab1PayPct round-trip");
            Check.Equal(original.SickSlab2PayPct, parsed.SickSlab2PayPct, "SickSlab2PayPct round-trip");
            Check.Equal(original.SickSlab3PayPctUnderFifty, parsed.SickSlab3PayPctUnderFifty, "SickSlab3PayPctUnderFifty round-trip");
            Check.Equal(original.SickSlab3PayPctFiftyPlus, parsed.SickSlab3PayPctFiftyPlus, "SickSlab3PayPctFiftyPlus round-trip");
            Check.Equal(original.SickAgeLimitYears, parsed.SickAgeLimitYears, "SickAgeLimitYears round-trip");
            Check.Equal(original.MaternityMonths, parsed.MaternityMonths, "MaternityMonths round-trip");
            Check.Equal(original.MaternityMaxUses, parsed.MaternityMaxUses, "MaternityMaxUses round-trip");
            Check.Equal(original.ChildcareMaxMonths, parsed.ChildcareMaxMonths, "ChildcareMaxMonths round-trip");
            Check.Equal(original.ChildcareCumulativeMonths, parsed.ChildcareCumulativeMonths, "ChildcareCumulativeMonths round-trip");
            Check.Equal(original.HajjDays, parsed.HajjDays, "HajjDays round-trip");
            Check.Equal(original.HajjMaxUses, parsed.HajjMaxUses, "HajjMaxUses round-trip");
            Check.Equal(original.PartTimeDefaultRatio, parsed.PartTimeDefaultRatio, "PartTimeDefaultRatio round-trip");
            Check.Equal(original.PermissionMaxPerMonth, parsed.PermissionMaxPerMonth, "PermissionMaxPerMonth round-trip");
            Check.Equal(original.PermissionMinHours, parsed.PermissionMinHours, "PermissionMinHours round-trip");
            Check.Equal(original.PermissionMaxHours, parsed.PermissionMaxHours, "PermissionMaxHours round-trip");
            Check.Equal(original.PermissionHoursPerDay, parsed.PermissionHoursPerDay, "PermissionHoursPerDay round-trip");
            Check.Equal(original.PermissionModeA, parsed.PermissionModeA, "PermissionModeA round-trip");
            Check.Equal(original.PermissionAllowExceedWithPrivilege, parsed.PermissionAllowExceedWithPrivilege, "PermissionAllowExceedWithPrivilege round-trip");
            Check.Equal(original.CarryForwardMaxDays, parsed.CarryForwardMaxDays, "CarryForwardMaxDays round-trip");
            Check.Equal(original.CarryForwardAllowed, parsed.CarryForwardAllowed, "CarryForwardAllowed round-trip");
        }

        private static void TestPolicySnapshotDeterminism()
        {
            LeavePolicy policy = BuildNonDefaultPolicy();
            string first = LeavePolicyStore.Serialize(policy);
            string second = LeavePolicyStore.Serialize(policy);
            Check.True(first == second, "serializing the same policy twice must be byte-identical");
            // parse -> serialize must also be stable (snapshot survives a reload)
            string third = LeavePolicyStore.Serialize(LeavePolicyStore.Parse(first));
            Check.True(first == third, "parse->serialize must be a fixed point");
        }

        private static void TestPolicyParseTolerance()
        {
            // unknown keys are ignored; unparsable values keep the default;
            // \n-only line endings and a missing trailing newline still parse.
            string text = "OrdinaryHolidayExcluded=0\nCasualMaxDays=not-a-number\nFutureUnknownKey=99\nPermissionModeA=1";
            LeavePolicy parsed = LeavePolicyStore.Parse(text);
            Check.Equal(false, parsed.OrdinaryHolidayExcluded, "known key must be applied");
            Check.Equal(2m, parsed.CasualMaxDays, "unparsable value must keep the default (2)");
            Check.Equal(true, parsed.PermissionModeA, "last known key must be applied");
            Check.Equal(3, parsed.PermissionMaxPerMonth, "untouched field must keep the default");

            LeavePolicy empty = LeavePolicyStore.Parse(null);
            Check.Equal(2m, empty.CasualMaxDays, "null text must produce the default policy");
            Check.Equal(false, empty.PermissionModeA, "null text must produce the default mode B");
        }

        private static void TestPartTimeToEntitlementPeriods()
        {
            DateTime fiscalStart = new DateTime(2026, 7, 1);
            DateTime fiscalEnd = new DateTime(2027, 6, 30);

            List<PartTimePeriod> periods = new List<PartTimePeriod>();
            // fully inside the window with an explicit 65 percent ratio
            PartTimePeriod inside = new PartTimePeriod();
            inside.StartDate = new DateTime(2026, 10, 1);
            inside.EndDate = new DateTime(2026, 12, 31);
            inside.OrdinaryRatio = 0.65m;
            inside.CasualRatio = 0.65m;
            inside.DecisionNo = "77";
            periods.Add(inside);
            // starts BEFORE the fiscal year - must be clamped to the window start
            PartTimePeriod clampedStart = new PartTimePeriod();
            clampedStart.StartDate = new DateTime(2026, 1, 1);
            clampedStart.EndDate = new DateTime(2026, 9, 30);
            clampedStart.OrdinaryRatio = 0.5m;
            clampedStart.CasualRatio = 0.5m;
            periods.Add(clampedStart);
            // ends AFTER the fiscal year - must be clamped to the window end
            PartTimePeriod clampedEnd = new PartTimePeriod();
            clampedEnd.StartDate = new DateTime(2027, 4, 1);
            clampedEnd.EndDate = new DateTime(2028, 3, 31);
            clampedEnd.OrdinaryRatio = 0.75m;
            clampedEnd.CasualRatio = 0.75m;
            periods.Add(clampedEnd);
            // completely outside the window - must be skipped
            PartTimePeriod outside = new PartTimePeriod();
            outside.StartDate = new DateTime(2025, 1, 1);
            outside.EndDate = new DateTime(2025, 12, 31);
            outside.OrdinaryRatio = 0.65m;
            outside.CasualRatio = 0.65m;
            periods.Add(outside);
            // null ratios default to 1 (full entitlement)
            PartTimePeriod nullRatios = new PartTimePeriod();
            nullRatios.StartDate = new DateTime(2027, 1, 1);
            nullRatios.EndDate = new DateTime(2027, 2, 28);
            periods.Add(nullRatios);

            List<EntitlementPeriodInput> mapped = PartTimeBLL.ToEntitlementPeriods(periods, fiscalStart, fiscalEnd);
            Check.Equal(4, mapped.Count, "outside-window period must be skipped, the rest mapped");
            // the mapper preserves the INPUT order, so mapped[0] is the fully
            // inside period, mapped[1] the clamped-start one, mapped[2] the
            // clamped-end one and mapped[3] the null-ratios one
            Check.Equal(new DateTime(2026, 10, 1), mapped[0].StartDate, "inside period must keep its own start");
            Check.Equal(new DateTime(2026, 12, 31), mapped[0].EndDate, "inside period must keep its own end");
            Check.Equal(0.65m, mapped[0].OrdinaryRatio, "inside period must keep its ratio");
            Check.True(mapped[0].Reason.IndexOf("65", StringComparison.Ordinal) >= 0, "reason must mention the ratio");
            Check.True(mapped[0].DecisionSource.IndexOf("77", StringComparison.Ordinal) >= 0, "decision source must carry the decision number");
            Check.Equal(fiscalStart, mapped[1].StartDate, "clamped start must equal the fiscal start");
            Check.Equal(new DateTime(2026, 9, 30), mapped[1].EndDate, "clamped-start period must keep the period end");
            Check.Equal(0.5m, mapped[1].OrdinaryRatio, "clamped-start period must keep its ratio");
            Check.Equal(new DateTime(2027, 4, 1), mapped[2].StartDate, "clamped-end period must keep the period start");
            Check.Equal(fiscalEnd, mapped[2].EndDate, "clamped end must equal the fiscal end");
            Check.Equal(0.75m, mapped[2].OrdinaryRatio, "clamped-end period must keep its ratio");
            Check.Equal(1m, mapped[3].OrdinaryRatio, "null ratio must default to full entitlement");
            Check.Equal(1m, mapped[3].CasualRatio, "null casual ratio must default to full entitlement");
            Check.True(mapped[3].ExemptFromReduction == false, "part-time periods are never exempt (exemption is maternity/hajj only)");

            // null list and empty list must return an empty mapping, not throw
            Check.Equal(0, PartTimeBLL.ToEntitlementPeriods(null, fiscalStart, fiscalEnd).Count, "null list maps to an empty result");
        }

        private static void TestPermissionValidateBounds()
        {
            LeavePolicy policy = new LeavePolicy();
            // defaults: min 1h, max 2h
            Check.Equal(1m, policy.PermissionMinHours, "default min hours must be 1");
            Check.Equal(2m, policy.PermissionMaxHours, "default max hours must be 2");

            LeavePermission ok1 = new LeavePermission();
            ok1.EmployeeId = 5;
            ok1.PermissionDate = new DateTime(2026, 12, 16);
            ok1.Hours = 1m;
            LeavePermissionBLL.ValidateBounds(ok1, policy); // must not throw

            LeavePermission ok2 = new LeavePermission();
            ok2.EmployeeId = 5;
            ok2.PermissionDate = new DateTime(2026, 12, 16);
            ok2.Hours = 2m;
            LeavePermissionBLL.ValidateBounds(ok2, policy); // must not throw

            Check.True(ThrowsBusiness(delegate
            {
                LeavePermission low = new LeavePermission();
                low.EmployeeId = 5;
                low.PermissionDate = new DateTime(2026, 12, 16);
                low.Hours = 0.5m;
                LeavePermissionBLL.ValidateBounds(low, policy);
            }), "half an hour must be below the minimum and rejected");

            Check.True(ThrowsBusiness(delegate
            {
                LeavePermission high = new LeavePermission();
                high.EmployeeId = 5;
                high.PermissionDate = new DateTime(2026, 12, 16);
                high.Hours = 3m;
                LeavePermissionBLL.ValidateBounds(high, policy);
            }), "three hours must be above the maximum and rejected");

            Check.True(ThrowsBusiness(delegate
            {
                LeavePermission noEmployee = new LeavePermission();
                noEmployee.PermissionDate = new DateTime(2026, 12, 16);
                noEmployee.Hours = 1m;
                LeavePermissionBLL.ValidateBounds(noEmployee, policy);
            }), "a permission without an employee must be rejected");

            Check.True(ThrowsBusiness(delegate
            {
                LeavePermission noDate = new LeavePermission();
                noDate.EmployeeId = 5;
                noDate.Hours = 1m;
                LeavePermissionBLL.ValidateBounds(noDate, policy);
            }), "a permission without a date must be rejected");
        }

        private static void TestEarlyReturnRefundedDays()
        {
            DateTime start = new DateTime(2026, 12, 1);
            // 8-day leave (1..8/12); actual return on 6/12 -> 5 used -> 3 refunded
            Check.Equal(3m, EarlyReturnBLL.RefundedDays(start, new DateTime(2026, 12, 6), 8m),
                "return after 5 used days of 8 must refund 3");
            // return on the first day: full posted deduction is kept
            Check.Equal(0m, EarlyReturnBLL.RefundedDays(start, start, 8m), "same-day return must refund 0");
            // return after the posted end: nothing left to refund
            Check.Equal(0m, EarlyReturnBLL.RefundedDays(start, new DateTime(2026, 12, 20), 8m), "return after the end must refund 0");
            // fractional posted days stay fractional
            Check.Equal(0.5m, EarlyReturnBLL.RefundedDays(start, new DateTime(2026, 12, 8), 7.5m),
                "7.5 posted days with 7 used must refund 0.5");
        }

        private static void TestEntryKindConstants()
        {
            string[] kinds = new string[]
            {
                LeaveWorkflowBLL.EntryDeduction,
                LeaveWorkflowBLL.EntryCancellation,
                LeaveWorkflowBLL.EntryAdjustment,
                LeaveWorkflowBLL.EntryAdminCorrection,
                LeaveWorkflowBLL.EntryCarryForwardIn,
                LeaveWorkflowBLL.EntryCarryForwardOut,
                LeaveWorkflowBLL.EntryPermissionDeduction,
                LeaveWorkflowBLL.EntryReturnAdjustment,
                LeaveWorkflowBLL.EntryOpeningBalance
            };
            // rule 5.4: all nine ledger movement kinds exist, are non-empty and unique
            for (int i = 0; i < kinds.Length; i++)
            {
                Check.True(!string.IsNullOrEmpty(kinds[i]), "entry kind " + i + " must be non-empty");
                for (int j = i + 1; j < kinds.Length; j++)
                {
                    Check.True(kinds[i] != kinds[j], "entry kinds must be distinct: " + kinds[i]);
                }
            }
            // deduction is negative, its cancellation reverse is a different kind
            Check.True(LeaveWorkflowBLL.EntryDeduction != LeaveWorkflowBLL.EntryCancellation,
                "cancellation must be a separate reverse-entry kind (never an edit)");
        }

        private static bool ThrowsBusiness(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (BusinessException)
            {
                return true;
            }
        }
    }
}
