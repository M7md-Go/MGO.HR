using System;
using HR.BLL;
using HR.Entities;
using HR.Helpers;
using AppContext = HR.Helpers.AppContext;

namespace HR.Tests
{
    /// <summary>
    /// Pure security-guard regression tests (phase 7 SE7 of the gradual
    /// refactoring). No database, no AppDomain session side effects beyond
    /// the AppContext static session which every test resets in finally.
    ///
    /// SG1 pins the fail-safe semantics of RequireAnyPermission (null/empty
    /// key lists deny, no session denies).
    /// SG2 pins the grant semantics (the exact key passes, ANY one of a set
    /// passes, administrators always pass, unrelated keys deny).
    /// SG3 pins that the sensitive write operations carry their permission
    /// guard as the FIRST statement - with no session they must throw
    /// SecurityException BEFORE any DAL access, so a future edit that moves
    /// or drops the guard fails here immediately.
    /// The guard key sets mirror the UI button gating exactly (FrmOvertime,
    /// FrmMonthLocks, FrmEmployeeFiles, FrmPublicHolidays, FrmMain database
    /// settings), so no user who could previously click the button is
    /// affected by the in-BLL re-check.
    /// All results are identical on Access and PostgreSQL by construction.
    /// </summary>
    public static class SecurityGuardTests
    {
        public static void RunAll()
        {
            TestRunner.Run("SG1: guards - RequireAnyPermission is fail-safe", TestRequireAnyFailSafe);
            TestRunner.Run("SG2: guards - grant semantics (exact key, any-of, admin)", TestRequireAnyGrants);
            TestRunner.Run("SG3: guards - sensitive operations reject an anonymous caller before any DAL access", TestGuardsAreFirstStatements);
        }

        private static void TestRequireAnyFailSafe()
        {
            try
            {
                User user = new User();
                user.UserId = 7;
                user.Username = "sg-user";
                AppContext.SetSession(user, false, new string[] { "Some.Permission" });

                ThrowsSecurityException(delegate { AppContext.RequireAnyPermission(null); }, "null key list denies");
                ThrowsSecurityException(delegate { AppContext.RequireAnyPermission(new string[] { }); }, "empty key list denies");
            }
            finally
            {
                AppContext.ClearSession();
            }

            // no session at all: denied even with a valid key list
            ThrowsSecurityException(delegate
            {
                AppContext.RequireAnyPermission(new string[] { "Some.Permission" });
            }, "no session denies even a valid key list");
        }

        private static void TestRequireAnyGrants()
        {
            try
            {
                User holder = new User();
                holder.UserId = 8;
                holder.Username = "sg-holder";
                AppContext.SetSession(holder, false, new string[] { "Overtime.Approve" });
                AppContext.RequireAnyPermission(new string[] { "Overtime.Approve", "Attendance.Edit" });

                User other = new User();
                other.UserId = 9;
                other.Username = "sg-other";
                AppContext.SetSession(other, false, new string[] { "Unrelated.Key" });
                ThrowsSecurityException(delegate
                {
                    AppContext.RequireAnyPermission(new string[] { "Overtime.Approve", "Attendance.Edit" });
                }, "unrelated permission does not unlock the operation");

                User admin = new User();
                admin.UserId = 1;
                admin.Username = "sg-admin";
                AppContext.SetSession(admin, true, new string[] { });
                AppContext.RequireAnyPermission(new string[] { "Anything.At.All" });
            }
            finally
            {
                AppContext.ClearSession();
            }
        }

        /// <summary>With NO session the guard must fire before any database
        /// call - otherwise the test would fail with a provider error instead
        /// of SecurityException, which is exactly the regression this pins.</summary>
        private static void TestGuardsAreFirstStatements()
        {
            try
            {
                AppContext.ClearSession();

                ThrowsSecurityException(delegate { OvertimeBLL.Approve(1); }, "overtime approve");
                ThrowsSecurityException(delegate { OvertimeBLL.Reject(1); }, "overtime reject");
                ThrowsSecurityException(delegate { MonthLockBLL.LockMonth(2026, 1); }, "month lock");
                ThrowsSecurityException(delegate { MonthLockBLL.UnlockMonth(2026, 1, "test"); }, "month unlock");
                ThrowsSecurityException(delegate { EmployeeFileBLL.Add(1, "Attachments/x.pdf", "General", null); }, "employee file add");
                ThrowsSecurityException(delegate { EmployeeFileBLL.Delete(1, 1); }, "employee file delete");
                ThrowsSecurityException(delegate { PublicHolidayBLL.Create(new DateTime(2026, 12, 16), "SG Test", false); }, "holiday create");
                ThrowsSecurityException(delegate { PublicHolidayBLL.Update(1, new DateTime(2026, 12, 16), "SG Test", false); }, "holiday update");
                ThrowsSecurityException(delegate { PublicHolidayBLL.Delete(1); }, "holiday delete");
                ThrowsSecurityException(delegate
                {
                    DatabaseSetupBLL.SaveConfigurationForSettings(new DatabaseSetupModel());
                }, "database settings save");

                // a limited session without the keys is denied the same way
                User limited = new User();
                limited.UserId = 10;
                limited.Username = "sg-limited";
                AppContext.SetSession(limited, false, new string[] { "Employees.View" });
                ThrowsSecurityException(delegate { OvertimeBLL.Approve(1); }, "overtime approve with unrelated session");
                ThrowsSecurityException(delegate { PublicHolidayBLL.Delete(1); }, "holiday delete with unrelated session");
            }
            finally
            {
                AppContext.ClearSession();
            }
        }

        private static void ThrowsSecurityException(Action action, string label)
        {
            try
            {
                action();
            }
            catch (System.Security.SecurityException)
            {
                return;
            }
            catch (Exception unexpected)
            {
                throw new Exception("SG: expected SecurityException for '" + label +
                    "' but got " + unexpected.GetType().Name);
            }
            throw new Exception("SG: expected SecurityException for '" + label + "' but nothing was thrown");
        }
    }
}
