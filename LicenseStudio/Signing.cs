using System;
using System.Security.Cryptography;
using System.Text;

namespace LicenseStudio
{
    /// <summary>
    /// RSA-2048/SHA-256 signing and verification for licence files. The
    /// developer's PRIVATE key is loaded from a local file in memory only -
    /// it is never embedded, never persisted inside the store and never
    /// committed to any repository. Verification accepts any RSA key XML
    /// (public-only or full), which also closes the sign/verify round trip
    /// in the QA tests without the real key.
    /// </summary>
    public static class Signing
    {
        /// <summary>Signs the payload text (UTF-8 bytes) with the PRIVATE key XML and
        /// returns the Base64 signature. Throws ArgumentException on a bad key.</summary>
        public static string Sign(string privateKeyXml, string payloadText)
        {
            string xml = (privateKeyXml ?? "").Trim();
            if (!IsPrivateKey(xml))
            {
                throw new ArgumentException("المفتاح المحدد ليس مفتاحًا خاصًا صالحًا (RSAKeyValue كاملة).");
            }
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
            {
                rsa.FromXmlString(xml);
                byte[] signature = rsa.SignData(Encoding.UTF8.GetBytes(payloadText ?? ""), new SHA256Managed());
                return Convert.ToBase64String(signature);
            }
        }

        /// <summary>True when the XML looks like a FULL (private) RSAKeyValue.</summary>
        public static bool IsPrivateKey(string keyXml)
        {
            string xml = (keyXml ?? "").Trim();
            return xml.Length > 0
                && xml.IndexOf("<RSAKeyValue>", StringComparison.OrdinalIgnoreCase) >= 0
                && xml.IndexOf("<D>", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Pure: a precise Arabic reason why the given XML is NOT a
        /// usable private key (null = it IS one). Distinguishes the three real
        /// cases the developer hits in practice: empty file, a completely
        /// different XML (e.g. picking LicenseStudio.xml - the COMPANY STORE -
        /// instead of the key), and a PUBLIC-only key (missing &lt;D&gt;).</summary>
        public static string DescribeKeyProblem(string keyXml)
        {
            string xml = (keyXml ?? "").Trim();
            if (xml.Length == 0)
            {
                return "\u0627\u0644\u0645\u0644\u0641 \u0641\u0627\u0631\u063a \u2014 \u0627\u0644\u0645\u0637\u0644\u0648\u0628 \u0645\u0644\u0641 \u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635 license-private.xml.";
            }
            if (xml.IndexOf("<RSAKeyValue>", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return "\u0627\u0644\u0645\u0644\u0641 \u0627\u0644\u0645\u062d\u062f\u062f \u0644\u064a\u0633 \u0645\u0644\u0641 \u0645\u0641\u062a\u0627\u062d \u0625\u0637\u0644\u0627\u064b\u064b (\u0644\u0627 \u064a\u062d\u0648\u064a RSAKeyValue).\n"
                    + "\u0645\u0644\u0641 LicenseStudio.xml \u0647\u0648 \u0645\u062e\u0632\u0646 \u0627\u0644\u0634\u0631\u0643\u0627\u062a \u0648\u0644\u064a\u0633 \u0645\u0641\u062a\u0627\u062d\u064b\u0627 \u2014 \u0627\u0644\u0645\u0637\u0644\u0648\u0628 \u0645\u0644\u0641 \u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635 license-private.xml \u0628\u062c\u0648\u0627\u0631 LicenseStudio.exe.";
            }
            if (xml.IndexOf("<D>", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return "\u0627\u0644\u0645\u0644\u0641 \u064a\u062d\u0648\u064a \u0645\u0641\u062a\u0627\u062d\u064b\u0627 \u0639\u0627\u0645\u064b\u0627 \u0641\u0642\u0637 (\u0628\u062f\u0648\u0646 \u0639\u0646\u0635\u0631 D) \u2014 \u0627\u0644\u062a\u0648\u0642\u064a\u0639 \u064a\u062a\u0637\u0644\u0628 \u0627\u0644\u0645\u0641\u062a\u0627\u062d \u0627\u0644\u062e\u0627\u0635 \u0627\u0644\u0643\u0627\u0645\u0644 (RSAKeyValue \u0643\u0627\u0645\u0644\u0629 \u0645\u0639 \u0639\u0646\u0635\u0631 D) \u0645\u0646 \u0645\u0644\u0641 license-private.xml.";
            }
            return null;
        }

        /// <summary>Verifies a signature with an ARBITRARY RSA key XML (public-only or full).</summary>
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

        /// <summary>Builds a public-only RSAKeyValue XML from Base64 modulus/exponent.</summary>
        public static string BuildPublicXml(string modulusBase64, string exponentBase64)
        {
            return "<RSAKeyValue><Modulus>" + (modulusBase64 ?? "").Trim()
                + "</Modulus><Exponent>" + (exponentBase64 ?? "").Trim() + "</Exponent></RSAKeyValue>";
        }

        /// <summary>Generates a fresh RSA-2048 key pair: returns the public-only XML and
        /// outputs the full private XML plus the Base64 modulus/exponent.</summary>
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
    }
}
