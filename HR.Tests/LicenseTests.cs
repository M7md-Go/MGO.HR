using System;
using HR.BLL;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the complete licensing system (LicenseBLL): the RSA/SHA-256
    /// signature verification against the embedded public key, the machine
    /// binding, the expiry logic and the file-format parsing. LC1 pins the full
    /// pipeline end-to-end with a real licence signed by the developer key
    /// (regenerate via Tools/LicenseManager.ps1 make-sample when rotating keys).
    /// Environment-dependent paths (registry machine code, AppSettings reads,
    /// the login/UI enforcement) are covered by the wiring itself.
    /// </summary>
    internal static class LicenseTests
    {
        // internal so other test suites (e.g. LicenseStudioTests) can reuse the
        // same authentic sample
        internal const string SamplePayloadBase64 =
            "TW9kZXJuVGltZS1MaWNlbnNlLVYxDQpMaWNlbnNlSWQ6IE1ULVNBTVBMRS0wMDAxDQpMaWNlbnNlZTog2LTYsdmD2Kkg2KfY" +
            "rtiq2KjYp9ixINin2YTZhti42KfZhQ0KSXNzdWVkQXQ6IDIwMjYtMTItMDENCkV4cGlyZXNBdDogMjA5OS0xMi0zMQ0KTWFj" +
            "aGluZUNvZGU6DQpOb3Rlczog2LnZitmG2Kkg2YXZiNmC2ZHYudipINmF2LPYqNmC2YvYpyDZhNin2K7Yqtio2KfYsdin2Kog" +
            "UUE=";

        internal const string SampleSignatureBase64 =
            "HCoB+8V06KxWKBl3731P9JMqhzFfZdDU9fuZlLWzo4FgcYjN4aliaPojWIFwwSN3J1F3myQNqAHRBfLECRAC5l9kXouHDpo0" +
            "4bxZ0ZB/ob9EjeA+db5Kcm8j0ZS3NhoEGFKGC1nwA3yszItZUjSeLOntmAZygQVZRCb1yJ11fXCNNhJkWo6nCLg0RuyLYjHt" +
            "ndok9be2zUqZ83fXcxO6d+Ebg8wT2qf/YsqjaTecqAzDwZhhaI5FsAlxEWr1sZHv3eKFnBxXkrhM/Hu94uR07O24P6GzFXiZ" +
            "BWTH8SgWXgZzpWh5sLCfYnz5Hehy7ScAT0ptc7YxQWbB+Dill18CMQ==";

        public static void RunAll()
        {
            TestRunner.Run("LC1: the known-good signed licence verifies end-to-end", TestSampleVerifies);
            TestRunner.Run("LC2: a tampered payload fails signature verification", TestTamperedFails);
            TestRunner.Run("LC3: machine binding - empty matches any machine, exact match otherwise", TestMachineBinding);
            TestRunner.Run("LC4: expiry days - negative when passed, null when unlimited", TestExpiryDays);
            TestRunner.Run("LC5: FormatMachineCode renders XXXX-XXXX-XXXX-XXXX", TestMachineCodeFormat);
            TestRunner.Run("LC6: garbage text is rejected as a licence", TestGarbageRejected);
            TestRunner.Run("TR1: trial days - 15 on day one, 1 on the last day, null after", TestTrialDaysRemaining);
            TestRunner.Run("TR2: trial line round-trip (build + parse with the same machine guid)", TestTrialLineRoundTrip);
            TestRunner.Run("TR3: tampered trial lines are rejected (date, stamp, foreign machine)", TestTrialTamper);
        }

        private static string BuildLicenseFile(string payloadBase64, string signatureBase64)
        {
            return "-----BEGIN MODERNTIME LICENSE-----\n"
                + payloadBase64 + "\n"
                + "-----BEGIN SIGNATURE-----\n"
                + signatureBase64 + "\n"
                + "-----END MODERNTIME LICENSE-----";
        }

        private static void TestSampleVerifies()
        {
            string fileText = BuildLicenseFile(SamplePayloadBase64, SampleSignatureBase64);
            LicenseInfo info;
            string error;
            bool ok = LicenseBLL.TryParseLicense(fileText, "ABCD-1234-ABCD-1234", out info, out error);
            Check.True(ok, "the developer-signed sample licence must verify (error: " + (error ?? "none") + ")");
            Check.Equal("\u0634\u0631\u0643\u0629 \u0627\u062e\u062a\u0628\u0627\u0631 \u0627\u0644\u0646\u0638\u0627\u0645", info.Licensee,
                "the parsed licensee matches the signed payload");
            Check.Equal("MT-SAMPLE-0001", info.LicenseId, "the parsed licence id matches");
            Check.Equal(new DateTime(2099, 12, 31), info.ExpiresAt.Value, "the parsed expiry is 2099-12-31");
            Check.True(info.IssuedAt != null && info.IssuedAt.Value == new DateTime(2026, 12, 1),
                "the parsed issue date is 2026-12-01");
        }

        private static void TestTamperedFails()
        {
            // flip one character inside the payload so the bytes no longer match the signature
            string tampered = SamplePayloadBase64.Substring(0, 20) + (SamplePayloadBase64[20] == 'A' ? 'B' : 'A')
                + SamplePayloadBase64.Substring(21);
            string fileText = BuildLicenseFile(tampered, SampleSignatureBase64);
            LicenseInfo info;
            string error;
            Check.True(!LicenseBLL.TryParseLicense(fileText, null, out info, out error),
                "a tampered licence must never verify");
            Check.True(error != null && error.Length > 0, "the failure carries an Arabic reason");
        }

        private static void TestMachineBinding()
        {
            Check.True(LicenseBLL.MatchMachine("", "ANY-CODE-HERE"), "an empty licence machine code floats across machines");
            Check.True(LicenseBLL.MatchMachine(null, "ANY-CODE-HERE"), "a null licence machine code floats across machines");
            Check.True(LicenseBLL.MatchMachine("ABCD-1234", "abcd-1234"), "the machine match is case-insensitive");
            Check.True(!LicenseBLL.MatchMachine("ABCD-1234", "FFFF-9999"), "a bound licence refuses another machine");
        }

        private static void TestExpiryDays()
        {
            DateTime today = new DateTime(2027, 3, 10);
            Check.Equal(-1, LicenseBLL.DaysBetween(today, new DateTime(2027, 3, 9)).Value,
                "yesterday reads as one day overdue");
            Check.Equal(5, LicenseBLL.DaysBetween(today, new DateTime(2027, 3, 15)).Value,
                "five days remain until the 15th");
            Check.True(LicenseBLL.DaysBetween(today, null) == null, "an empty expiry is unlimited");
            Check.True(LicenseBLL.ParseDate("not-a-date") == null, "non-date text parses to null");
            Check.True(LicenseBLL.ParseDate("") == null, "empty text parses to null");
            Check.Equal(new DateTime(2028, 1, 2), LicenseBLL.ParseDate("2028-01-02").Value,
                "the invariant yyyy-MM-dd parse works");
        }

        private static void TestMachineCodeFormat()
        {
            byte[] hash = new byte[] { 0x12, 0x34, 0x56, 0x78, 0x9a, 0xbc, 0xde, 0xf0 };
            Check.Equal("1234-5678-9ABC-DEF0", LicenseBLL.FormatMachineCode(hash),
                "eight hash bytes render as four upper-case groups");
            Check.Equal("????-????-????-????", LicenseBLL.FormatMachineCode(null),
                "a missing hash renders as question marks instead of throwing");
        }

        private static void TestGarbageRejected()
        {
            LicenseInfo info;
            string error;
            Check.True(!LicenseBLL.TryParseLicense("hello world", null, out info, out error),
                "text without the licence structure is rejected");
            Check.True(!LicenseBLL.TryParseLicense(null, null, out info, out error),
                "a null text is rejected");
            string payload;
            string signature;
            Check.True(!LicenseBLL.SplitLicenseText("no markers here", out payload, out signature),
                "SplitLicenseText refuses text without the signature marker");
        }

        private static void TestTrialDaysRemaining()
        {
            DateTime today = new DateTime(2026, 12, 7);
            Check.Equal(15, LicenseBLL.ComputeTrialDaysRemaining(today, today).Value,
                "the trial shows 15 days on its first day");
            Check.Equal(1, LicenseBLL.ComputeTrialDaysRemaining(today.AddDays(-14), today).Value,
                "the last trial day still shows 1 remaining day");
            Check.True(LicenseBLL.ComputeTrialDaysRemaining(today.AddDays(-15), today) == null,
                "the day after the trial ends there is no remaining time");
            Check.Equal(15, LicenseBLL.ComputeTrialDaysRemaining(today.AddDays(5), today).Value,
                "a future start (clock moved back) clamps to day one instead of extending the trial");
            Check.True(LicenseBLL.TrialDays == 15, "the built-in trial lasts exactly 15 days");
        }

        private static void TestTrialLineRoundTrip()
        {
            string guid = "8c4f2a10-77d3-4e5a-9b1c-2f6e0d8a5b33";
            string line = LicenseBLL.BuildTrialLine("2026-12-07", guid);
            Check.True(line.Length == 27 && line[10] == ';', "the line is yyyy-MM-dd;stamp16");
            Check.True(line.EndsWith(";") == false, "no trailing separator");
            DateTime start;
            Check.True(LicenseBLL.TryParseTrialLine(line, guid, out start),
                "the same machine guid parses its own trial line");
            Check.Equal(new DateTime(2026, 12, 7), start, "the parsed start date matches");
            Check.True(LicenseBLL.TryParseTrialLine("  " + line + "  ", guid, out start),
                "surrounding whitespace is tolerated");
            Check.True(LicenseBLL.TryParseTrialLine(line.ToUpperInvariant(), guid, out start),
                "the hex stamp is case-insensitive");
        }

        private static void TestTrialTamper()
        {
            string guid = "8c4f2a10-77d3-4e5a-9b1c-2f6e0d8a5b33";
            string line = LicenseBLL.BuildTrialLine("2026-12-07", guid);
            DateTime start;
            // a rolled-back date no longer matches the stamp
            string olderDate = "2026-11-07" + line.Substring(10);
            Check.True(!LicenseBLL.TryParseTrialLine(olderDate, guid, out start),
                "editing the start date invalidates the machine-bound stamp");
            // a flipped stamp character is rejected
            string stamp = line.Substring(11);
            string flippedStamp = line.Substring(0, 11)
                + (stamp[0] == 'A' ? 'B' : 'A') + stamp.Substring(1);
            Check.True(!LicenseBLL.TryParseTrialLine(flippedStamp, guid, out start),
                "a corrupted stamp is rejected");
            // a line copied from another machine is worthless here
            Check.True(!LicenseBLL.TryParseTrialLine(line, "another-machine-guid", out start),
                "a trial record from a foreign machine is rejected");
            // malformed lines are rejected outright
            Check.True(!LicenseBLL.TryParseTrialLine(null, guid, out start), "null is rejected");
            Check.True(!LicenseBLL.TryParseTrialLine("", guid, out start), "empty is rejected");
            Check.True(!LicenseBLL.TryParseTrialLine("2026-12-07", guid, out start),
                "a line without the stamp separator is rejected");
            Check.True(!LicenseBLL.TryParseTrialLine("2026/12/07;" + stamp, guid, out start),
                "a non yyyy-MM-dd date is rejected");
        }
    }
}
