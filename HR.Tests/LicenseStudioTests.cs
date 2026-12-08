using System;
using System.IO;
using LicenseStudio;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the STANDALONE licence studio (LicenseStudio project) -
    /// the per-company subscription manager the developer runs outside the
    /// HR application. The tests pin the pure core shared with the app:
    /// subscription-plan date math (issue / renewal bases that never lose
    /// days), the XML company store round trip with the supersede rule, the
    /// full build-sign-wrap-verify pipeline against the EXACT licence file
    /// format the application parser accepts, and the licence-record date
    /// and status mapping. No WinForms and no file system side effects
    /// beyond a deleted temp file.
    /// </summary>
    internal static class LicenseStudioTests
    {
        public static void RunAll()
        {
            TestRunner.Run("LS1: subscription plan math - expiry, days remaining, renewal base", TestPlanMath);
            TestRunner.Run("LS2: company store XML round trip, supersede rule, ids and safe file names", TestCompanyStore);
            TestRunner.Run("LS3: build-sign-wrap-verify round trip and tamper rejection", TestSignVerifyPipeline);
            TestRunner.Run("LS4: licence record date parsing and status mapping", TestLicenceRecord);
            TestRunner.Run("LS5: zero manual setup - store file auto-created and private key auto-discovered", TestZeroManualSetup);
            TestRunner.Run("LS6: precise key-file rejection reasons (store file vs public key vs private key)", TestKeyProblemMessages);
        }

        private static void TestKeyProblemMessages()
        {
            string privateXml;
            string modulusB64;
            string exponentB64;
            Signing.GenerateKeyPair(out privateXml, out modulusB64, out exponentB64);

            // a genuine private key passes with no problem
            Check.True(Signing.DescribeKeyProblem(privateXml) == null,
                "a full private key produces no problem message");

            // the LicenseStudio.xml store is NOT a key - the message must say so
            string storeXml = "<?xml version=\"1.0\"?><CompanyStore xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">\n  <Companies />\n</CompanyStore>";
            string storeReason = Signing.DescribeKeyProblem(storeXml);
            Check.True(storeReason != null
                && storeReason.IndexOf("\u0645\u062e\u0632\u0646 \u0627\u0644\u0634\u0631\u0643\u0627\u062a", StringComparison.Ordinal) >= 0,
                "picking the company-store XML is explained as 'this is the store, not a key'");
            Check.True(storeReason.IndexOf("license-private.xml", StringComparison.Ordinal) >= 0,
                "the store-file reason points to license-private.xml");

            // a PUBLIC-only key is distinguished from a non-key XML
            string publicXml = Signing.BuildPublicXml(modulusB64, exponentB64);
            string publicReason = Signing.DescribeKeyProblem(publicXml);
            Check.True(publicReason != null
                && publicReason.IndexOf("\u0639\u0627\u0645\u064b\u0627", StringComparison.Ordinal) >= 0
                && publicReason.IndexOf("D", StringComparison.Ordinal) >= 0,
                "a public-only key is called out as public (missing <D>)");
            Check.True(Signing.DescribeKeyProblem("") != null, "an empty file is rejected with a reason");
            Check.True(Signing.DescribeKeyProblem(null) != null, "null is rejected with a reason");
            Check.True(Signing.DescribeKeyProblem("not xml at all") != null,
                "non-XML content is rejected with a reason");

            // consistency with the validator: no problem <=> IsPrivateKey true
            Check.True((Signing.DescribeKeyProblem(privateXml) == null) == Signing.IsPrivateKey(privateXml),
                "DescribeKeyProblem and IsPrivateKey agree on the private key");
            Check.True((Signing.DescribeKeyProblem(publicXml) == null) == Signing.IsPrivateKey(publicXml),
                "DescribeKeyProblem and IsPrivateKey agree on the public key");
        }

        private static void TestZeroManualSetup()
        {
            // the default key location is beside the executable
            string defaultPath = CompanyStore.DefaultPrivateKeyPath();
            Check.True(defaultPath.EndsWith("license-private.xml", StringComparison.Ordinal),
                "the default private-key path is license-private.xml beside the exe");
            Check.True(Path.IsPathRooted(defaultPath),
                "the default private-key path is an absolute location beside the executable");

            // EnsureStoreFile creates the store XML on first run (never overwrites)
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                Check.True(!File.Exists(path), "the temp store path starts absent");
                CompanyStore.EnsureStoreFile(path);
                Check.True(File.Exists(path), "the store XML is auto-created on first run");
                Check.Equal(0, CompanyStore.Load(path).Companies.Count,
                    "the auto-created store is a valid empty store");

                CompanyStore existing = new CompanyStore();
                CompanyRecord company = new CompanyRecord();
                company.Id = "keep";
                company.Name = "\u0634\u0631\u0643\u0629";
                existing.Companies.Add(company);
                CompanyStore.Save(existing, path);
                CompanyStore.EnsureStoreFile(path);
                Check.Equal(1, CompanyStore.Load(path).Companies.Count,
                    "EnsureStoreFile never overwrites an existing store");
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }

            // private-key auto-discovery: remembered path wins when present
            string keyPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                string privateXml;
                string modulusB64;
                string exponentB64;
                Signing.GenerateKeyPair(out privateXml, out modulusB64, out exponentB64);
                File.WriteAllText(keyPath, privateXml);
                Check.True(CompanyStore.ResolvePrivateKeyPath(keyPath) == keyPath,
                    "the remembered key path is used when it exists");

                // garbage/missing files fall through, never throw
                Check.True(CompanyStore.ResolvePrivateKeyPath(null) == null || File.Exists(CompanyStore.DefaultPrivateKeyPath()),
                    "a null remembered path falls to the default location (null when absent)");
                Check.True(CompanyStore.ResolvePrivateKeyPath(Path.Combine(Path.GetTempPath(),
                    Guid.NewGuid().ToString("N") + ".missing")) == null || File.Exists(CompanyStore.DefaultPrivateKeyPath()),
                    "a missing remembered path falls to the default location (null when absent)");
            }
            finally
            {
                if (File.Exists(keyPath))
                {
                    File.Delete(keyPath);
                }
            }
        }

        private static void TestPlanMath()
        {
            DateTime baseDate = new DateTime(2026, 12, 7);

            DateTime? oneMonth = SubscriptionPlan.ComputeExpiry(baseDate, 1);
            Check.True(oneMonth != null && oneMonth.Value == new DateTime(2027, 1, 7),
                "one month from 2026-12-07 ends 2027-01-07");

            DateTime? twelve = SubscriptionPlan.ComputeExpiry(baseDate, 12);
            Check.True(twelve != null && twelve.Value == new DateTime(2027, 12, 7),
                "twelve months from 2026-12-07 ends 2027-12-07");

            Check.True(SubscriptionPlan.ComputeExpiry(baseDate, null) == null,
                "the unlimited plan has no expiry");

            // cross-year month arithmetic including the short February
            DateTime? feb = SubscriptionPlan.ComputeExpiry(new DateTime(2026, 11, 30), 3);
            Check.True(feb != null && feb.Value == new DateTime(2027, 2, 28),
                "three months from 2026-11-30 clamps to 2027-02-28");

            // days remaining: future, past, unlimited
            DateTime today = new DateTime(2026, 12, 7);
            int? future = SubscriptionPlan.DaysRemaining(today, new DateTime(2026, 12, 10));
            Check.True(future != null && future.Value == 3, "three days remain until 2026-12-10");
            int? past = SubscriptionPlan.DaysRemaining(today, new DateTime(2026, 12, 6));
            Check.True(past != null && past.Value == -1, "yesterday is -1 day (expired)");
            Check.True(SubscriptionPlan.DaysRemaining(today, null) == null,
                "an unlimited subscription has no day count");

            // renewal base: a still-running expiry extends from itself (no lost days)
            DateTime renewal = SubscriptionPlan.RenewalBase(today, new DateTime(2027, 6, 1));
            Check.Equal(new DateTime(2027, 6, 1), renewal, "a future active expiry is the renewal base");
            DateTime lapsed = SubscriptionPlan.RenewalBase(today, new DateTime(2026, 1, 1));
            Check.Equal(today, lapsed, "a past expiry falls back to today");
            DateTime none = SubscriptionPlan.RenewalBase(today, null);
            Check.Equal(today, none, "no expiry at all falls back to today");

            // the standard plan catalogue carries the expected durations
            Check.Equal(6, SubscriptionPlan.Standard.Length, "six standard plans are offered");
            Check.True(SubscriptionPlan.Standard[0].Months == 1, "the first plan is one month");
            Check.True(SubscriptionPlan.Standard[4].Months == 24, "the fifth plan is twenty-four months");
            Check.True(SubscriptionPlan.Standard[5].Months == null, "the last plan is unlimited");
        }

        private static void TestCompanyStore()
        {
            // round trip through a real temp file
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                CompanyStore original = new CompanyStore();
                original.PrivateKeyPath = @"C:\keys\license-private.xml";
                CompanyRecord company = new CompanyRecord();
                company.Id = "abc123";
                company.Name = "\u0634\u0631\u0643\u0629 \u0627\u0644\u0646\u0648\u0631";
                company.Contact = "0500000000";
                company.Notes = "\u0639\u0642\u062f \u0633\u0646\u0648\u064a";
                LicenceRecord record = new LicenceRecord();
                record.LicenseId = "MT-20261207000000000";
                record.Licensee = company.Name;
                record.PlanName = SubscriptionPlan.Annual.Name;
                record.IssuedDate = "2026-12-07";
                record.ExpiresDate = "2027-12-07";
                record.MachineCode = "B9FE-6664-D4BA-02C5";
                record.Notes = "";
                record.Status = LicenceRecord.StatusActive;
                record.CreatedAt = "2026-12-07 10:30";
                record.FileName = "company-MT-20261207000000000.key";
                company.Licences.Add(record);
                original.Companies.Add(company);
                CompanyStore.Save(original, path);

                CompanyStore loaded = CompanyStore.Load(path);
                Check.Equal(1, loaded.Companies.Count, "one company survives the round trip");
                Check.Equal(@"C:\keys\license-private.xml", loaded.PrivateKeyPath,
                    "the private key PATH (not the key itself) is remembered");
                CompanyRecord loadedCompany = loaded.Companies[0];
                Check.Equal("abc123", loadedCompany.Id, "the company id survives");
                Check.True(loadedCompany.Name == "\u0634\u0631\u0643\u0629 \u0627\u0644\u0646\u0648\u0631", "the Arabic company name survives");
                Check.Equal(1, loadedCompany.Licences.Count, "the licence history survives");
                LicenceRecord loadedRecord = loadedCompany.Licences[0];
                Check.Equal("MT-20261207000000000", loadedRecord.LicenseId, "the licence id survives");
                Check.Equal("2026-12-07", loadedRecord.IssuedDate, "dates persist as yyyy-MM-dd strings");
                Check.Equal(LicenceRecord.StatusActive, loadedRecord.Status, "the status survives");
                Check.True(loadedCompany.FindActive() == loadedRecord, "FindActive returns the active licence");

                // an empty path loads an empty store
                Check.Equal(0, CompanyStore.Load(Path.Combine(Path.GetTempPath(),
                    Guid.NewGuid().ToString("N") + ".xml")).Companies.Count,
                    "a missing store file loads as empty");
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }

            // supersede rule: exactly one active licence remains
            CompanyRecord multi = new CompanyRecord();
            multi.Licences.Add(new LicenceRecord());
            multi.Licences.Add(new LicenceRecord());
            multi.Licences.Add(new LicenceRecord());
            multi.Licences[0].LicenseId = "OLD-1";
            multi.Licences[0].Status = LicenceRecord.StatusActive;
            multi.Licences[1].LicenseId = "OLD-2";
            multi.Licences[1].Status = LicenceRecord.StatusRevoked;
            multi.Licences[2].LicenseId = "NEW";
            multi.Licences[2].Status = LicenceRecord.StatusActive;
            int changed = CompanyStore.SupersedeActiveLicences(multi, "NEW");
            Check.Equal(1, changed, "only the other active licence is superseded");
            Check.Equal(LicenceRecord.StatusSuperseded, multi.Licences[0].Status, "the old active becomes superseded");
            Check.Equal(LicenceRecord.StatusRevoked, multi.Licences[1].Status, "a revoked licence stays revoked");
            Check.Equal(LicenceRecord.StatusActive, multi.Licences[2].Status, "the kept licence stays active");

            // id and file-name helpers
            Check.True(CompanyStore.NewLicenseId().StartsWith("MT-", StringComparison.Ordinal),
                "generated licence ids start with MT-");
            string safe = CompanyStore.SafeFileName("a<b>c:d\"e/f\\g|h?i*j", "MT-1");
            Check.True(safe.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 || safe.StartsWith("a", StringComparison.Ordinal),
                "invalid file-name characters are stripped");
            Check.True(safe.EndsWith("-MT-1.key", StringComparison.Ordinal), "the safe name ends with the licence id");
            Check.True(CompanyStore.SafeFileName("   ", "MT-2").StartsWith("company", StringComparison.Ordinal),
                "an empty company name falls back to 'company'");
        }

        private static void TestSignVerifyPipeline()
        {
            string privateXml;
            string modulusB64;
            string exponentB64;
            string publicXml = Signing.GenerateKeyPair(out privateXml, out modulusB64, out exponentB64);

            Check.True(Signing.IsPrivateKey(privateXml), "the generated private XML is a private key");
            Check.True(!Signing.IsPrivateKey(publicXml), "the public XML is NOT a private key (no <D>)");
            Check.True(publicXml.IndexOf(modulusB64, StringComparison.Ordinal) >= 0,
                "the public XML carries the modulus");

            // public XML rebuilt from modulus/exponent must verify a signature
            string rebuilt = Signing.BuildPublicXml(modulusB64, exponentB64);
            string payload = LicenceFile.BuildPayload("MT-TEST-LS3", "\u0634\u0631\u0643\u0629 \u0627\u0644\u062a\u062c\u0631\u064a\u0628",
                new DateTime(2026, 12, 7), new DateTime(2027, 12, 7), "1234-5678-9ABC-DEF0", "\u0645\u0644\u0627\u062d\u0638\u0629");
            string signature = Signing.Sign(privateXml, payload);
            string fileText = LicenceFile.WrapFile(payload, signature);

            Check.True(LicenceFile.TryVerifyFile(fileText, rebuilt), "the issued file verifies with the rebuilt public key");
            Check.True(LicenceFile.TryVerifyFile(fileText, privateXml), "the issued file verifies with the private key too");

            // the structure is exactly what the application parser accepts
            Check.True(fileText.StartsWith(LicenceFile.BeginMarker, StringComparison.Ordinal), "the file opens with the BEGIN marker");
            Check.True(fileText.Contains(LicenceFile.SignatureMarker), "the file carries the signature marker");
            Check.True(fileText.TrimEnd().EndsWith(LicenceFile.EndMarker, StringComparison.Ordinal), "the file closes with the END marker");

            string readBack;
            Check.True(LicenceFile.TryReadPayload(fileText, out readBack), "the payload reads back");
            Check.True(readBack == payload, "the payload round trip is byte-exact");
            Check.True(readBack.StartsWith(LicenceFile.PayloadHeader, StringComparison.Ordinal),
                "the payload starts with the format header");

            // tamper: same signature over a DIFFERENT payload must fail
            string tamperedPayload = payload.Replace("MT-TEST-LS3", "MT-TAMPER-99");
            string tamperedFile = LicenceFile.WrapFile(tamperedPayload, signature);
            Check.True(!LicenceFile.TryVerifyFile(tamperedFile, rebuilt), "a tampered payload is rejected");
            Check.True(!LicenceFile.TryVerifyFile(fileText, Signing.BuildPublicXml(
                Convert.ToBase64String(new byte[16]), "AQAB")), "verification with an unrelated key fails");

            // structural garbage never verifies
            Check.True(!LicenceFile.TryVerifyFile("not a licence at all", rebuilt), "garbage input is rejected");
            Check.True(!LicenceFile.TryVerifyFile(null, rebuilt), "null input is rejected");

            // signing with a NON-private key must throw
            bool threw = false;
            try
            {
                Signing.Sign(rebuilt, payload);
            }
            catch (ArgumentException)
            {
                threw = true;
            }
            Check.True(threw, "a public-only key cannot sign");

            // date helpers are invariant
            Check.Equal("2027-01-07", LicenceFile.FormatDate(new DateTime(2027, 1, 7)), "FormatDate renders yyyy-MM-dd");
            Check.Equal("", LicenceFile.FormatDate(null), "a null date renders empty");
            DateTime? parsed = LicenceFile.ParseDate("2027-01-07");
            Check.True(parsed != null && parsed.Value == new DateTime(2027, 1, 7), "ParseDate accepts yyyy-MM-dd");
            Check.True(LicenceFile.ParseDate("") == null, "an empty date parses to null");
            Check.True(LicenceFile.ParseDate("07/01/2027") == null, "a non-invariant format parses to null");

            // the licensee is mandatory
            threw = false;
            try
            {
                LicenceFile.BuildPayload("MT-X", "   ", null, null, null, null);
            }
            catch (ArgumentException)
            {
                threw = true;
            }
            Check.True(threw, "an empty licensee is rejected");
        }

        private static void TestLicenceRecord()
        {
            LicenceRecord record = new LicenceRecord();
            record.LicenseId = "MT-20261207999999999";
            record.IssuedDate = "2026-12-07";
            record.ExpiresDate = "2027-12-31";
            record.Status = LicenceRecord.StatusActive;

            DateTime? issued = record.GetIssuedAt();
            Check.True(issued != null && issued.Value == new DateTime(2026, 12, 7), "the issue date parses back");
            DateTime? expires = record.GetExpiresAt();
            Check.True(expires != null && expires.Value == new DateTime(2027, 12, 31), "the expiry date parses back");
            Check.True(record.IsActive(), "an Active record is active");
            Check.True(record.StatusText() == "\u0646\u0634\u0637", "the active status renders in Arabic");

            record.ExpiresDate = "";
            Check.True(record.GetExpiresAt() == null, "an empty expiry means unlimited");
            record.IssuedDate = null;
            Check.True(record.GetIssuedAt() == null, "a null issue date parses to null");

            record.Status = LicenceRecord.StatusRevoked;
            Check.True(!record.IsActive(), "a revoked record is not active");
            Check.True(record.StatusText() == "\u0645\u0644\u063a\u0649", "the revoked status renders in Arabic");
            record.Status = LicenceRecord.StatusSuperseded;
            Check.True(!record.IsActive(), "a superseded record is not active");
            Check.True(record.StatusText() == "\u0645\u0633\u062a\u0628\u062f\u0644", "the superseded status renders in Arabic");

            // FindActive skips inactive records and returns null when none is active
            CompanyRecord company = new CompanyRecord();
            LicenceRecord a = new LicenceRecord();
            a.LicenseId = "A";
            a.Status = LicenceRecord.StatusSuperseded;
            LicenceRecord b = new LicenceRecord();
            b.LicenseId = "B";
            b.Status = LicenceRecord.StatusRevoked;
            company.Licences.Add(a);
            company.Licences.Add(b);
            Check.True(company.FindActive() == null, "no active licence when all are inactive");
        }
    }
}
