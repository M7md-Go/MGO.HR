using System;
using System.Collections.Generic;

namespace HR.Tests
{
    /// <summary>
    /// Minimal QA harness for C# 5 / .NET 4.0 with no external test framework
    /// (CI has no VS test runner). Assertions throw TestFailureException;
    /// TestRunner counts pass/fail and Process exit code signals CI failure.
    /// </summary>
    internal class TestFailureException : Exception
    {
        public TestFailureException(string message)
            : base(message)
        {
        }
    }

    internal static class Check
    {
        public static void True(bool condition, string message)
        {
            if (!condition)
            {
                throw new TestFailureException(message);
            }
        }

        public static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new TestFailureException(message + " (expected: " + expected + ", actual: " + actual + ")");
            }
        }
    }

    internal static class TestRunner
    {
        private static int _passed;
        private static int _failed;

        public static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " :: " + ex.Message);
            }
        }

        public static int Finish()
        {
            Console.WriteLine();
            Console.WriteLine("Passed: " + _passed + ", Failed: " + _failed + ", Total: " + (_passed + _failed));
            return _failed == 0 ? 0 : 1;
        }
    }
}
