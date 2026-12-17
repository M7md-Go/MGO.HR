using System;
using System.Globalization;
using System.Security.Cryptography;

namespace HR.Helpers
{
    /// <summary>
    /// Password hashing per design decision D6 / rule 21 (S-02 upgrade):
    /// - v2 (current): PBKDF2 via Rfc2898DeriveBytes (available in .NET 4.0),
    ///   per-password random 32-byte salt, iteration count embedded in the
    ///   stored hash so it can evolve without a schema migration.
    ///   Stored format: "PBKDF2$&lt;iterations&gt;$&lt;hash-hex&gt;" in Users.PwdHash.
    /// - v1 (legacy): hex(SHA-256(utf8(salt_hex + password))) — still verified
    ///   transparently; UserBLL upgrades the row to PBKDF2 after the first
    ///   successful login so no forced password reset is ever required.
    /// Plaintext is never stored; comparison is constant-time.
    /// </summary>
    public static class PasswordHasher
    {
        private const string V2Prefix = "PBKDF2$";
        private const int HashBytes = 32;

        /// <summary>Default iteration count; overridable via Sec.Pbkdf2Iterations.</summary>
        public const int DefaultIterations = 10000;

        private const int MinIterations = 1000;
        private const int MaxIterations = 10000000;

        private static int _iterations = DefaultIterations;

        /// <summary>
        /// Iterations used for NEW hashes. Set from AppSettings at login /
        /// settings refresh (SettingsBLL.Refresh); out-of-range values keep
        /// the previous value so a corrupted setting can never weaken hashing.
        /// </summary>
        public static int Iterations
        {
            get { return _iterations; }
            set
            {
                if (value >= MinIterations && value <= MaxIterations)
                {
                    _iterations = value;
                }
            }
        }

        /// <summary>Generates a 32-byte random salt as 64 uppercase hex characters.</summary>
        public static string NewSalt()
        {
            byte[] salt = new byte[32];
            using (RNGCryptoServiceProvider generator = new RNGCryptoServiceProvider())
            {
                generator.GetBytes(salt);
            }
            return BytesToHex(salt);
        }

        /// <summary>Computes the v2 (PBKDF2) hash string stored in Users.PwdHash.</summary>
        public static string Hash(string password, string saltHex)
        {
            if (password == null)
            {
                throw new ArgumentNullException("password");
            }
            if (string.IsNullOrWhiteSpace(saltHex))
            {
                throw new ArgumentNullException("saltHex");
            }
            return V2Prefix + Iterations.ToString(CultureInfo.InvariantCulture) + "$"
                + BytesToHex(DeriveKey(password, saltHex, Iterations));
        }

        /// <summary>True when the stored hash uses the legacy SHA-256 v1 format.</summary>
        public static bool IsLegacyHash(string storedHash)
        {
            return !string.IsNullOrEmpty(storedHash)
                && !storedHash.StartsWith(V2Prefix, StringComparison.Ordinal);
        }

        /// <summary>True when the password matches the stored hash (v1 or v2, constant-time compare).</summary>
        public static bool Verify(string password, string saltHex, string storedHash)
        {
            if (string.IsNullOrEmpty(storedHash))
            {
                return false;
            }
            if (IsLegacyHash(storedHash))
            {
                return CompareConstantTime(ComputeLegacyHash(password, saltHex), storedHash);
            }
            string[] parts = storedHash.Split('$');
            int iterations;
            if (parts.Length != 3 ||
                !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out iterations) ||
                iterations < MinIterations || iterations > MaxIterations)
            {
                return false;
            }
            string computed;
            try
            {
                computed = BytesToHex(DeriveKey(password, saltHex, iterations));
            }
            catch (ArgumentException)
            {
                return false;
            }
            return CompareConstantTime(computed, parts[2]);
        }

        /// <summary>Legacy v1 algorithm, kept for verification and gradual upgrade only.</summary>
        private static string ComputeLegacyHash(string password, string saltHex)
        {
            if (password == null)
            {
                throw new ArgumentNullException("password");
            }
            if (string.IsNullOrWhiteSpace(saltHex))
            {
                throw new ArgumentNullException("saltHex");
            }
            byte[] salt = HexToBytes(saltHex);
            byte[] passwordBytes = System.Text.Encoding.UTF8.GetBytes(password);
            byte[] input = new byte[salt.Length + passwordBytes.Length];
            Array.Copy(salt, input, salt.Length);
            Array.Copy(passwordBytes, 0, input, salt.Length, passwordBytes.Length);

            using (SHA256 sha = SHA256.Create())
            {
                return BytesToHex(sha.ComputeHash(input));
            }
        }

        private static byte[] DeriveKey(string password, string saltHex, int iterations)
        {
            using (Rfc2898DeriveBytes derive = new Rfc2898DeriveBytes(password, HexToBytes(saltHex), iterations))
            {
                return derive.GetBytes(HashBytes);
            }
        }

        private static bool CompareConstantTime(string left, string right)
        {
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }
            int diff = 0;
            for (int index = 0; index < left.Length; index++)
            {
                diff |= left[index] ^ right[index];
            }
            return diff == 0;
        }

        private static string BytesToHex(byte[] bytes)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder(bytes.Length * 2);
            foreach (byte value in bytes)
            {
                text.Append(value.ToString("X2"));
            }
            return text.ToString();
        }

        private static byte[] HexToBytes(string hex)
        {
            byte[] bytes = new byte[hex.Length / 2];
            for (int index = 0; index < bytes.Length; index++)
            {
                bytes[index] = Convert.ToByte(hex.Substring(index * 2, 2), 16);
            }
            return bytes;
        }
    }
}
