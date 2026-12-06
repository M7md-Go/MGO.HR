using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL
{
    /// <summary>Detailed inspection result for a licence file (manager screen).</summary>
    public class LicenseInspection
    {
        public bool FileStructureOk;
        public bool SignatureValid;      // verified against the EMBEDDED public key
        public LicenseInfo Info;         // null until signature + payload parse succeed
        public bool MachineMatches;      // licence covers the given machine code
        public bool NotExpired;
        public int? DaysRemaining;       // negative = expired; null = unlimited
        public string SummaryError;      // Arabic reason when the file cannot be trusted
    }

    /// <summary>
    /// Developer-side issuing engine behind the in-app licence manager screen
    /// (FrmLicenseManager): builds the payload, signs it with the developer's
    /// RSA-2048 PRIVATE key, wraps the PEM-like licence file and generates new
    /// key pairs. The private key is NEVER embedded in the application and
    /// NEVER committed to the public repository - it is loaded from a local
    /// file on the developer's machine at runtime only, so a client install
    /// can display this screen but can never produce a licence the app
    /// accepts (verification always uses the embedded public key). The pure
    /// helpers are unit-testable; the one end-to-end wrapper,
    /// IssueSignedLicense, is permission-gated (Settings.Manage).
    /// </summary>
    public static class LicenseIssuerBLL
    {
        /// <summary>File name searched next to the executable for the developer's private key.</summary>
        public const string DefaultPrivateKeyFileName = "license-private.xml";

        /// <summary>Pure: true for XXXX-XXXX-XXXX-XXXX (hex, case-insensitive) or empty (any machine).</summary>
        public static bool IsValidMachineCodeFormat(string machineCode)
        {
            string code = (machineCode ?? "").Trim();
            if (code.Length == 0)
            {
                return true;
            }
            string[] parts = code.Split('-');
            if (parts.Length != 4)
            {
                return false;
            }
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length != 4)
                {
                    return false;
                }
                for (int c = 0; c < parts[i].Length; c++)
                {
                    if (!Uri.IsHexDigit(parts[i][c]))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>Pure: builds the payload text exactly like the PowerShell tool —
        /// header first, then "Key: value" lines joined with CRLF. Licensee is
        /// required; empty licence id/issue date get sensible defaults.</summary>
        public static string BuildPayload(string licenseId, string licensee, DateTime? issuedAt,
            DateTime? expiresAt, string machineCode, string notes)
        {
            string owner = (licensee ?? "").Trim();
            if (owner.Length == 0)
            {
                throw new BusinessException("اسم الشركة (المرخَّص له) إلزامي لإصدار الترخيص.");
            }
            if (!IsValidMachineCodeFormat(machineCode))
            {
                throw new BusinessException("رمز الجهاز يجب أن يكون بصيغة XXXX-XXXX-XXXX-XXXX (أو فارغًا للعمل على أي جهاز).");
            }
            string id = (licenseId ?? "").Trim();
            if (id.Length == 0)
            {
                id = "MT-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
            }
            DateTime issued = (issuedAt ?? DateTime.Now.Date).Date;
            string[] lines = new string[]
            {
                LicenseBLL.PayloadHeader,
                "LicenseId: " + id,
                "Licensee: " + owner,
                "IssuedAt: " + issued.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "ExpiresAt: " + (expiresAt == null ? "" : expiresAt.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                "MachineCode: " + (machineCode ?? "").Trim(),
                "Notes: " + (notes ?? "").Trim()
            };
            return string.Join("\r\n", lines);
        }

        /// <summary>Pure: signs the payload text (UTF-8 bytes) with the given PRIVATE key
        /// XML using RSA/SHA-256 and returns the Base64 signature. Throws
        /// BusinessException with an Arabic reason on a missing/invalid key.</summary>
        public static string Sign(string privateKeyXml, string payloadText)
        {
            string xml = (privateKeyXml ?? "").Trim();
            if (xml.Length == 0)
            {
                throw new BusinessException("لا يوجد مفتاح خاص — حدّد ملف " + DefaultPrivateKeyFileName
                    + " أولًا (المفتاح الخاص لا يُخزَّن داخل البرنامج أبدًا).");
            }
            if (!IsPrivateKeyXml(xml))
            {
                throw new BusinessException("المفتاح المحدد ليس مفتاحًا خاصًا صالحًا — التوقيع يتطلب ملف المفتاح الخاص الكامل.");
            }
            try
            {
                using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
                {
                    rsa.FromXmlString(xml);
                    byte[] signature = rsa.SignData(Encoding.UTF8.GetBytes(payloadText ?? ""), new SHA256Managed());
                    return Convert.ToBase64String(signature);
                }
            }
            catch (BusinessException)
            {
                throw;
            }
            catch (Exception error)
            {
                throw new BusinessException("تعذّر التوقيع بالمفتاح الخاص: " + error.Message);
            }
        }

        /// <summary>Pure: true when the XML looks like a FULL (private) RSAKeyValue —
        /// a public-only key cannot sign.</summary>
        public static bool IsPrivateKeyXml(string keyXml)
        {
            string xml = (keyXml ?? "").Trim();
            return xml.Length > 0
                && xml.IndexOf("<RSAKeyValue>", StringComparison.OrdinalIgnoreCase) >= 0
                && xml.IndexOf("<D>", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Pure: verifies a signature with an ARBITRARY RSA key XML (public-only
        /// or full) — used by the key-generation flow and by the QA tests to
        /// close the sign/verify round trip without the embedded key.</summary>
        public static bool VerifyWithKey(string keyXml, byte[] payload, byte[] signature)
        {
            string xml = (keyXml ?? "").Trim();
            if (xml.Length == 0 || payload == null || signature == null)
            {
                return false;
            }
            try
            {
                using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
                {
                    rsa.FromXmlString(xml);
                    return rsa.VerifyData(payload, new SHA256Managed(), signature);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Pure: builds a public-only RSAKeyValue XML from Base64 modulus/exponent
        /// (exactly the two values embedded in LicenseKeys.cs).</summary>
        public static string BuildPublicXml(string modulusBase64, string exponentBase64)
        {
            return "<RSAKeyValue><Modulus>" + (modulusBase64 ?? "").Trim()
                + "</Modulus><Exponent>" + (exponentBase64 ?? "").Trim() + "</Exponent></RSAKeyValue>";
        }

        /// <summary>Pure: wraps payload text + Base64 signature into the PEM-like licence
        /// file format, with both blocks wrapped at 64 characters.</summary>
        public static string WrapFile(string payloadText, string signatureBase64)
        {
            string payloadBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(payloadText ?? ""));
            return LicenseBLL.FileBeginMarker + "\r\n"
                + Wrap64(payloadBase64) + "\r\n"
                + LicenseBLL.SignatureMarker + "\r\n"
                + Wrap64(signatureBase64) + "\r\n"
                + LicenseBLL.FileEndMarker + "\r\n";
        }

        /// <summary>Pure: splits Base64 into 64-character CRLF lines (PEM style).</summary>
        public static string Wrap64(string base64)
        {
            string text = base64 ?? "";
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < text.Length; i += 64)
            {
                if (builder.Length > 0)
                {
                    builder.Append("\r\n");
                }
                builder.Append(text.Substring(i, Math.Min(64, text.Length - i)));
            }
            return builder.ToString();
        }

        /// <summary>Pure: full inspection of a licence file for the manager screen —
        /// structure, signature against the EMBEDDED public key, payload fields,
        /// machine binding and expiry. Never throws; SummaryError carries the
        /// Arabic reason when the file cannot be trusted.</summary>
        public static LicenseInspection Inspect(string licenceText, string machineCode)
        {
            LicenseInspection result = new LicenseInspection();
            string text = (licenceText ?? "").Trim();
            if (text.Length == 0)
            {
                result.SummaryError = "لا يوجد نص ترخيص لفحصه.";
                return result;
            }
            string payloadBase64;
            string signatureBase64;
            if (!LicenseBLL.SplitLicenseText(text, out payloadBase64, out signatureBase64))
            {
                result.SummaryError = "الصيغة غير معروفة — الملف يجب أن يحتوي " + LicenseBLL.FileBeginMarker
                    + " و" + LicenseBLL.SignatureMarker + ".";
                return result;
            }
            result.FileStructureOk = true;
            byte[] payload;
            byte[] signature;
            try
            {
                payload = Convert.FromBase64String(payloadBase64);
                signature = Convert.FromBase64String(signatureBase64);
            }
            catch (FormatException)
            {
                result.SummaryError = "محتوى الملف ليس Base64 صالحًا.";
                return result;
            }
            result.SignatureValid = LicenseBLL.VerifySignature(payload, signature);
            if (!result.SignatureValid)
            {
                result.SummaryError = "التوقيع الرقمي غير صحيح — الملف معدَّل أو غير صادر بمفتاح المطور.";
                return result;
            }
            LicenseInfo info = LicenseBLL.ParsePayload(Encoding.UTF8.GetString(payload));
            if (info == null)
            {
                result.SummaryError = "بنية الترخيص غير مفهومة بعد التحقق من التوقيع.";
                return result;
            }
            result.Info = info;
            result.MachineMatches = LicenseBLL.MatchMachine(info.MachineCode, machineCode);
            result.DaysRemaining = LicenseBLL.DaysBetween(DateTime.Now.Date, info.ExpiresAt);
            result.NotExpired = info.ExpiresAt == null || info.ExpiresAt.Value >= DateTime.Now.Date;
            return result;
        }

        /// <summary>Generates a fresh RSA-2048 key pair (dev machine only): returns the
        /// public-only XML and outputs the full private XML plus the Base64
        /// modulus/exponent that must be pasted into HR.BLL/LicenseKeys.cs.</summary>
        public static string GenerateKeyPair(out string privateXml, out string modulusBase64, out string exponentBase64)
        {
            privateXml = null;
            modulusBase64 = null;
            exponentBase64 = null;
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(2048))
            {
                RSAParameters parameters = rsa.ExportParameters(true);
                privateXml = rsa.ToXmlString(true);
                modulusBase64 = Convert.ToBase64String(parameters.Modulus);
                exponentBase64 = Convert.ToBase64String(parameters.Exponent);
                return rsa.ToXmlString(false);
            }
        }

        /// <summary>End-to-end issuing used by the manager screen: permission-gated
        /// (Settings.Manage), builds the payload, signs it with the developer's
        /// private key and returns the complete licence file text. The caller
        /// decides where the file is written (SaveFileDialog) — this method
        /// itself performs no I/O and never persists the private key.</summary>
        public static string IssueSignedLicense(string privateKeyXml, string licenseId, string licensee,
            DateTime? issuedAt, DateTime? expiresAt, string machineCode, string notes)
        {
            AppContext.RequirePermission("Settings.Manage");
            string payload = BuildPayload(licenseId, licensee, issuedAt, expiresAt, machineCode, notes);
            string signature = Sign(privateKeyXml, payload);
            return WrapFile(payload, signature);
        }
    }
}
