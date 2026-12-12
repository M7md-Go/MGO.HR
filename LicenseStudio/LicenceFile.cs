using System;
using System.Text;

namespace LicenseStudio
{
    /// <summary>
    /// Builds and reads ModernTime licence files in the EXACT format the
    /// application parser (HR.BLL/LicenseBLL) accepts: a PEM-like wrapper
    /// with Base64 payload (the CRLF field lines) and Base64 signature. The
    /// format constants mirror LicenseKeys/LicenseBLL; single source of truth
    /// for this tool.
    /// </summary>
    public static class LicenceFile
    {
        public const string PayloadHeader = "ModernTime-License-V1";
        public const string BeginMarker = "-----BEGIN MODERNTIME LICENSE-----";
        public const string EndMarker = "-----END MODERNTIME LICENSE-----";
        public const string SignatureMarker = "-----BEGIN SIGNATURE-----";

        /// <summary>Pure: builds the payload text — header first, then "Key: value"
        /// lines joined with CRLF. Licensee is required.</summary>
        public static string BuildPayload(string licenseId, string licensee, DateTime? issuedAt,
            DateTime? expiresAt, string machineCode, string notes)
        {
            string owner = (licensee ?? "").Trim();
            if (owner.Length == 0)
            {
                throw new ArgumentException("اسم الشركة (المرخَّص له) إلزامي.");
            }
            string[] lines = new string[]
            {
                PayloadHeader,
                "LicenseId: " + (licenseId ?? "").Trim(),
                "Licensee: " + owner,
                "IssuedAt: " + FormatDate(issuedAt),
                "ExpiresAt: " + FormatDate(expiresAt),
                "MachineCode: " + (machineCode ?? "").Trim(),
                "Notes: " + (notes ?? "").Trim()
            };
            return string.Join("\r\n", lines);
        }

        /// <summary>Pure: yyyy-MM-dd invariant; null renders as an empty value.</summary>
        public static string FormatDate(DateTime? date)
        {
            return date == null ? "" : date.Value.Date.ToString("yyyy-MM-dd");
        }

        /// <summary>Pure: yyyy-MM-dd invariant parse; anything else = null.</summary>
        public static DateTime? ParseDate(string raw)
        {
            string text = (raw ?? "").Trim();
            if (text.Length == 0)
            {
                return null;
            }
            DateTime parsed;
            if (!DateTime.TryParseExact(text, "yyyy-MM-dd", null,
                System.Globalization.DateTimeStyles.None, out parsed))
            {
                return null;
            }
            return parsed.Date;
        }

        /// <summary>Pure: wraps payload text + Base64 signature into the licence file format,
        /// both blocks wrapped at 64 characters (PEM style).</summary>
        public static string WrapFile(string payloadText, string signatureBase64)
        {
            string payloadBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(payloadText ?? ""));
            return BeginMarker + "\r\n"
                + Wrap64(payloadBase64) + "\r\n"
                + SignatureMarker + "\r\n"
                + Wrap64(signatureBase64) + "\r\n"
                + EndMarker + "\r\n";
        }

        /// <summary>Pure: splits Base64 into 64-character CRLF lines.</summary>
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

        /// <summary>Pure: splits the file (structure only) and decodes the payload back to
        /// its plain text. Signature validity is checked separately by TryVerifyFile.
        /// The END marker is alphabetic (valid Base64 chars) so the tail is cut at it.</summary>
        public static bool TryReadPayload(string fileText, out string payloadText)
        {
            payloadText = null;
            string text = (fileText ?? "").Trim();
            int sigIndex = text.IndexOf(SignatureMarker, StringComparison.Ordinal);
            if (sigIndex < 0)
            {
                return false;
            }
            int payloadStart = text.IndexOf(BeginMarker, StringComparison.Ordinal);
            payloadStart = payloadStart < 0 ? 0 : payloadStart + BeginMarker.Length;
            string payloadBase64 = OnlyBase64(text.Substring(payloadStart, sigIndex - payloadStart));
            string tail = text.Substring(sigIndex + SignatureMarker.Length);
            int endIndex = tail.IndexOf(EndMarker, StringComparison.Ordinal);
            if (endIndex >= 0)
            {
                tail = tail.Substring(0, endIndex);
            }
            string signatureBase64 = OnlyBase64(tail);
            if (payloadBase64.Length == 0 || signatureBase64.Length == 0)
            {
                return false;
            }
            try
            {
                payloadText = Encoding.UTF8.GetString(Convert.FromBase64String(payloadBase64));
                return payloadText.StartsWith(PayloadHeader, StringComparison.Ordinal);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>Pure: full verification of a licence file with the given RSA key XML.</summary>
        public static bool TryVerifyFile(string fileText, string keyXml)
        {
            string payloadText;
            if (!TryReadPayload(fileText, out payloadText))
            {
                return false;
            }
            string text = (fileText ?? "").Trim();
            int sigIndex = text.IndexOf(SignatureMarker, StringComparison.Ordinal);
            string tail = text.Substring(sigIndex + SignatureMarker.Length);
            int endIndex = tail.IndexOf(EndMarker, StringComparison.Ordinal);
            if (endIndex >= 0)
            {
                tail = tail.Substring(0, endIndex);
            }
            string signatureBase64 = OnlyBase64(tail);
            try
            {
                return Signing.VerifyWithKey(keyXml, Encoding.UTF8.GetBytes(payloadText),
                    Convert.FromBase64String(signatureBase64));
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>Pure: keeps A-Za-z0-9+/= only (strips line wraps and any noise).</summary>
        public static string OnlyBase64(string text)
        {
            StringBuilder builder = new StringBuilder();
            string input = text ?? "";
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')
                    || c == '+' || c == '/' || c == '=')
                {
                    builder.Append(c);
                }
            }
            return builder.ToString();
        }
    }
}
