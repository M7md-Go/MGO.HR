using System;

namespace HR.Tests
{
    internal static class Program
    {
        private static int Main()
        {
            Console.WriteLine("ModernTime 2.0 QA suite (HR.Tests) - pure logic, no database.");
            AttendanceEngineTests.RunAll();
            PasswordHasherTests.RunAll();
            DatabaseConfigTests.RunAll();
            DatabaseSetupBllTests.RunAll();
            DalSignatureTests.RunAll();
            PostgreSqlSqlTranslatorTests.RunAll();
            PostgreSqlSchemaUpgradesTests.RunAll();
            MonthLockTests.RunAll();
            LicenseTests.RunAll();
            LicenseStudioTests.RunAll();
            DataTransferTests.RunAll();
            LeaveEngineTests.RunAll();
            LeaveWorkflowTests.RunAll();
            LeaveOpsTests.RunAll();
            ScheduleRulesTests.RunAll();
            SecurityGuardTests.RunAll();
            ArabicDataTests.RunAll();
            return TestRunner.Finish();
        }
    }
}
