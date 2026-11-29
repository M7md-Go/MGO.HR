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
            return TestRunner.Finish();
        }
    }
}
