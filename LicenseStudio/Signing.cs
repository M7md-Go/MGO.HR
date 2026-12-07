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
