using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace HR.DAL
{
    /// <summary>
    /// Protects connection secrets with Windows DPAPI (CurrentUser scope).
    /// The cipher is bound to the Windows user profile of the machine that
    /// produced it; no plaintext secret is ever written to configuration
    /// files or logs. No additional entropy constant is used on purpose:
    /// a static entropy embedded in the binary adds no real protection.
    /// </summary>
    public static class ProtectedConfig
    {
        /// <summary>Encrypts a secret with DPAPI and returns Base64, or empty for empty input.</summary>
        public static string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain))
            {
                return string.Empty;
            }
            byte[] plainBytes = Encoding.UTF8.GetBytes(plain);
            try
            {
                byte[] cipherBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
                return Convert.ToBase64String(cipherBytes);
            }
            finally
            {
                Array.Clear(plainBytes, 0, plainBytes.Length);
            }
        }

        /// <summary>Decrypts a Base64 DPAPI cipher; throws an Arabic error when invalid.</summary>
        public static string Unprotect(string cipher)
        {
            if (string.IsNullOrEmpty(cipher))
            {
                return string.Empty;
            }
            byte[] cipherBytes;
            try
            {
                cipherBytes = Convert.FromBase64String(cipher);
            }
            catch (FormatException error)
            {
                throw new InvalidOperationException(
                    "قيمة سرية محفوظة تالفة أو ليست بصيغة التشفير المتوقع.", error);
            }
            try
            {
                byte[] plainBytes = ProtectedData.Unprotect(cipherBytes, null, DataProtectionScope.CurrentUser);
                string plain = Encoding.UTF8.GetString(plainBytes);
                Array.Clear(plainBytes, 0, plainBytes.Length);
                return plain;
            }
            catch (CryptographicException error)
            {
                throw new InvalidOperationException(
                    "تعذر فك تشفير الإعداد السري (DPAPI) — ربما نُشئ على مستخدم أو جهاز آخر. أعد إدخال كلمة المرور.",
                    error);
            }
        }
    }
}
