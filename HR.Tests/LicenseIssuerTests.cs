using System;
using HR.BLL;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the in-app licence issuing engine (LicenseIssuerBLL) that
    /// powers the FrmLicenseManager screen: payload building, machine-code
    /// validation, the sign/verify round trip with a freshly generated key
    /// pair, the licence file wrapping round-tripped through the production
    /// parser, and the inspection pipeline. The embedded-key verification
    /// itself is pinned by LC1-LC6; these tests close the ISSUING side.
    /// </summary>
    internal static class LicenseIssuerTests
    {
        public static void RunAll()
        {
            TestRunner.Run("LM1: BuildPayload produces the exact CRLF field format with defaults", TestBuildPayload);
            TestRunner.Run("LM2: machine code validation accepts XXXX-XXXX-XXXX-XXXX or empty only", TestMachineCodeValidation);
            TestRunner.Run("LM3: sign/verify round trip with a generated key pair (and tamper rejection)", TestSignVerifyRoundTrip);
            TestRunner.Run("LM4: WrapFile output round-trips through the production parser", TestWrapFileRoundTrip);
            TestRunner.Run("LM5: Inspect classifies structure, signature, machine binding and expiry", TestInspection);
        }

        private static void TestBuildPayload()
        {
            string payload = LicenseIssuerBLL.BuildPayload("MT-TEST-0001", "\u0634\u0631\u0643\u0629 \u0627\u0644\u0646\u0648\u0631",
                new DateTime(2026, 12, 6), new DateTime(2027, 12, 31), "1234-5678-9ABC-DEF0", "\u0645\u0644\u0627\u062d\u0638\u0627\u062a");
            string[] lines = payload.Split(new string[] { "\r\n" }, StringSplitOptions.None);
            Check.Equal(7, lines.Length, "the payload carries header + six field lines");
            Check.Equal("ModernTime-License-V1", lines[0], "the header is the first line");
            Check.Equal("LicenseId: MT-TEST-0001", lines[1], "the licence id line");
            Check.True(lines[2] == "Licensee: \u0634\u0631\u0643\u0629 \u0627\u0644\u0646\u0648\u0631", "the licensee line");
            Check.Equal("IssuedAt: 2026-12-06", lines[3], "the issue date line");
            Check.Equal("ExpiresAt: 2027-12-31", lines[4], "the expiry line");
            Check.Equal("MachineCode: 1234-5678-9ABC-DEF0", lines[5], "the machine code line");
            Check.True(lines[6] == "Notes: \u0645\u0644\u0627\u062d\u0638\u0627\u062a", "the notes line");

            // defaults: empty id -> MT-yyyyMMdd-HHmm, empty expiry -> "ExpiresAt: "
            string defaulted = LicenseIssuerBLL.BuildPayload(null, "\u0634\u0631\u0643\u0629", null, null, null, null);
            string[] defaultedLines = defaulted.Split(new string[] { "\r\n" }, StringSplitOptions.None);
            Check.True(defaultedLines[1].StartsWith("LicenseId: MT-", StringComparison.Ordinal),
                "an empty licence id gets the automatic MT- id");
            Check.Equal("ExpiresAt: ", defaultedLines[4], "an empty expiry stays an empty value");
            Check.Equal("MachineCode: ", defaultedLines[5], "an empty machine code stays an empty value");

            // licensee is mandatory
            bool threw = false;
            try
            {
                LicenseIssuerBLL.BuildPayload(null, "   ", null, null, null, null);
            }
            catch (BusinessException)
            {
                threw = true;
            }
            Check.True(threw, "an empty licensee is rejected with a business error");

            // malformed machine code is rejected
            threw = false;
            try
            {
                LicenseIssuerBLL.BuildPayload(null, "\u0634\u0631\u0643\u0629", null, null, "BAD-CODE", null);
            }
            catch (BusinessException)
            {
                threw = true;
            }
            Check.True(threw, "a malformed machine code is rejected with a business error");
        }

        private static void TestMachineCodeValidation()
        {
            Check.True(LicenseIssuerBLL.IsValidMachineCodeFormat("1234-5678-9ABC-DEF0"), "upper-case hex groups are valid");
            Check.True(LicenseIssuerBLL.IsValidMachineCodeFormat("abcd-ef01-2345-6789"), "lower-case hex groups are valid");
            Check.True(LicenseIssuerBLL.IsValidMachineCodeFormat(""), "empty means any machine");
            Check.True(LicenseIssuerBLL.IsValidMachineCodeFormat(null), "null means any machine");
            Check.True(LicenseIssuerBLL.IsValidMachineCodeFormat("  ABCD-1234-ABCD-1234  "), "surrounding spaces are trimmed");
            Check.True(!LicenseIssuerBLL.IsValidMachineCodeFormat("12345-678-9ABC-DEF0"), "wrong group length is rejected");
            Check.True(!LicenseIssuerBLL.IsValidMachineCodeFormat("1234-5678-9ABC"), "missing group is rejected");
            Check.True(!LicenseIssuerBLL.IsValidMachineCodeFormat("1234-5678-9ABG-DEF0"), "non-hex character is rejected");
            Check.True(!LicenseIssuerBLL.IsValidMachineCodeFormat("plain text"), "plain text is rejected");
        }

        private static void TestSignVerifyRoundTrip()
        {
            string privateXml;
            string modulusBase64;
            string exponentBase64;
            string publicXml = LicenseIssuerBLL.GenerateKeyPair(out privateXml, out modulusBase64, out exponentBase64);
            Check.True(LicenseIssuerBLL.IsPrivateKeyXml(privateXml), "the generated private XML is a full (private) key");
            Check.True(!LicenseIssuerBLL.IsPrivateKeyXml(publicXml), "the public-only XML is not mistaken for a private key");
            Check.True(modulusBase64.Length > 300, "the modulus is a full RSA-2048 modulus");
            Check.Equal("AQAB", exponentBase64, "the standard public exponent");

            string payload = LicenseIssuerBLL.BuildPayload("MT-ROUNDTRIP-0001", "\u0634\u0631\u0643\u0629 \u0627\u062e\u062a\u0628\u0627\u0631",
                new DateTime(2026, 12, 6), new DateTime(2099, 12, 31), "", "");
            string signature = LicenseIssuerBLL.Sign(privateXml, payload);

            string derivedPublicXml = LicenseIssuerBLL.BuildPublicXml(modulusBase64, exponentBase64);
            byte[] payloadBytes = System.Text.Encoding.UTF8.GetBytes(payload);
            byte[] signatureBytes = Convert.FromBase64String(signature);
            Check.True(LicenseIssuerBLL.VerifyWithKey(derivedPublicXml, payloadBytes, signatureBytes),
                "a signature made with the private key verifies with the derived public key");
            Check.True(LicenseIssuerBLL.VerifyWithKey(publicXml, payloadBytes, signatureBytes),
                "the same signature verifies with the generated public XML");

            byte[] tampered = (byte[])payloadBytes.Clone();
            tampered[5] = (byte)(tampered[5] ^ 0x01);
            Check.True(!LicenseIssuerBLL.VerifyWithKey(derivedPublicXml, tampered, signatureBytes),
                "a single flipped payload byte fails verification");

            // a public-only key cannot sign
            bool threw = false;
            try
            {
                LicenseIssuerBLL.Sign(publicXml, payload);
            }
            catch (BusinessException)
            {
                threw = true;
            }
            Check.True(threw, "signing with a public-only key is rejected with a business error");

            threw = false;
            try
            {
                LicenseIssuerBLL.Sign("", payload);
            }
            catch (BusinessException)
            {
                threw = true;
            }
            Check.True(threw, "signing without a private key is rejected with a business error");
        }

        private static void TestWrapFileRoundTrip()
        {
            string payload = LicenseIssuerBLL.BuildPayload("MT-WRAP-0001", "\u0634\u0631\u0643\u0629 \u0627\u062e\u062a\u0628\u0627\u0631",
                new DateTime(2026, 12, 6), new DateTime(2099, 12, 31), "1234-5678-9ABC-DEF0", "");
            string signature = LicenseIssuerBLL.Sign(NewThrowawayPrivateKey(), payload);
            string fileText = LicenseIssuerBLL.WrapFile(payload, signature);

            Check.True(fileText.StartsWith("-----BEGIN MODERNTIME LICENSE-----", StringComparison.Ordinal),
                "the wrapped file starts with the begin marker");
            Check.True(fileText.Contains("-----BEGIN SIGNATURE-----"), "the wrapped file carries the signature marker");
            Check.True(fileText.TrimEnd().EndsWith("-----END MODERNTIME LICENSE-----", StringComparison.Ordinal),
                "the wrapped file ends with the end marker");

            // the production parser must split it back into the exact same blocks
            string payloadBase64;
            string signatureBase64;
            Check.True(LicenseBLL.SplitLicenseText(fileText, out payloadBase64, out signatureBase64),
                "the production splitter accepts the generated file");
            Check.Equal(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(payload)), payloadBase64,
                "the payload survives the wrap/unwrap round trip byte-exact");
            Check.Equal(signature, signatureBase64, "the signature survives the wrap/unwrap round trip byte-exact");
        }

        private static void TestInspection()
        {
            // authentic signed licence (the LC1 developer sample, empty machine = any machine)
            string fileText = "-----BEGIN MODERNTIME LICENSE-----\r\n"
                + LicenseTests.SamplePayloadBase64 + "\r\n"
                + "-----BEGIN SIGNATURE-----\r\n"
                + LicenseTests.SampleSignatureBase64 + "\r\n"
                + "-----END MODERNTIME LICENSE-----";
            LicenseInspection ok = LicenseIssuerBLL.Inspect(fileText, "ABCD-1234-ABCD-1234");
            Check.True(ok.FileStructureOk, "the sample file structure is recognised");
            Check.True(ok.SignatureValid, "the sample signature verifies against the embedded key");
            Check.True(ok.Info != null, "the sample payload parses into fields");
            Check.Equal("MT-SAMPLE-0001", ok.Info.LicenseId, "the inspected licence id matches");
            Check.True(ok.MachineMatches, "an empty machine code covers any machine");
            Check.True(ok.NotExpired, "the 2099 sample is not expired");

            // a tampered payload is flagged, not parsed
            string tamperedPayload = LicenseTests.SamplePayloadBase64.Substring(0, 20)
                + (LicenseTests.SamplePayloadBase64[20] == 'A' ? 'B' : 'A')
                + LicenseTests.SamplePayloadBase64.Substring(21);
            string tamperedFile = "-----BEGIN MODERNTIME LICENSE-----\r\n" + tamperedPayload
                + "\r\n-----BEGIN SIGNATURE-----\r\n" + LicenseTests.SampleSignatureBase64
                + "\r\n-----END MODERNTIME LICENSE-----";
            LicenseInspection bad = LicenseIssuerBLL.Inspect(tamperedFile, null);
            Check.True(bad.SummaryError != null, "a tampered licence carries an Arabic summary error");
            Check.True(bad.Info == null, "a tampered licence never parses into fields");

            // garbage is rejected at the structure level
            LicenseInspection garbage = LicenseIssuerBLL.Inspect("hello world", null);
            Check.True(!garbage.FileStructureOk, "garbage fails the structure check");
            Check.True(garbage.SummaryError != null, "garbage carries a summary error");

            Check.True(LicenseIssuerBLL.Inspect("", null).SummaryError != null, "empty text carries a summary error");
            Check.True(LicenseIssuerBLL.Inspect(null, null).SummaryError != null, "null text carries a summary error");
        }

        /// <summary>Signs the wrap-test payload with a fresh throwaway key pair -
        /// LM4 only needs parser round-trip equality, not embedded-key trust.</summary>
        private static string NewThrowawayPrivateKey()
        {
            string privateXml;
            string modulusBase64;
            string exponentBase64;
            LicenseIssuerBLL.GenerateKeyPair(out privateXml, out modulusBase64, out exponentBase64);
            return privateXml;
        }
    }
}
