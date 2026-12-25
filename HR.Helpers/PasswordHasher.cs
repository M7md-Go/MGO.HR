using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace HR.Helpers
{
    public static class PasswordHasher
    {
        public const string Algorithm = "PBKDF2-SHA256";
        public const int DefaultIterations = 120000;
        public const int DerivedKeyLength = 32;
        private const int MinConfiguredIterations = 10000;
        private const int MaxIterations = 1000000;
        private const int SaltLength = 32;

        public static string NewSalt()
        {
            byte[] salt = new byte[SaltLength];
            using (RNGCryptoServiceProvider generator = new RNGCryptoServiceProvider())
            {
                generator.GetBytes(salt);
            }
            return BytesToHex(salt);
        }

        public static int GetConfiguredIterations()
        {
            string configured = System.Configuration.ConfigurationManager.AppSettings["Security.Pbkdf2Iterations"];
            int iterations;
            if (int.TryParse(configured, NumberStyles.None, CultureInfo.InvariantCulture, out iterations) &&
                iterations >= MinConfiguredIterations && iterations <= MaxIterations)
            {
                return iterations;
            }
            return DefaultIterations;
        }

        public static string Hash(string password, string saltHex)
        {
            return Hash(password, saltHex, GetConfiguredIterations());
        }

        public static string Hash(string password, string saltHex, int iterations)
        {
            if (password == null)
            {
                throw new ArgumentNullException("password");
            }
            if (iterations < 1 || iterations > MaxIterations)
            {
                throw new ArgumentOutOfRangeException("iterations");
            }
            byte[] salt = HexToBytes(saltHex, SaltLength);
            byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
            byte[] derived = DeriveKey(passwordBytes, salt, iterations, DerivedKeyLength);
            return Algorithm + "$" + iterations.ToString(CultureInfo.InvariantCulture) + "$" +
                DerivedKeyLength.ToString(CultureInfo.InvariantCulture) + "$" + BytesToHex(derived);
        }

        public static bool Verify(string password, string saltHex, string storedHash)
        {
            if (password == null || string.IsNullOrEmpty(saltHex) || string.IsNullOrEmpty(storedHash))
            {
                return false;
            }
            try
            {
                byte[] salt = HexToBytes(saltHex, SaltLength);
                string[] parts = storedHash.Split('$');
                if (parts.Length == 1)
                {
                    if (!IsHex(storedHash, DerivedKeyLength * 2))
                    {
                        return false;
                    }
                    byte[] expected = HexToBytes(storedHash, DerivedKeyLength);
                    byte[] actual = ComputeLegacyHash(password, salt);
                    return CompareConstantTime(actual, expected);
                }
                int iterations;
                int keyLength;
                byte[] expectedPbkdf2;
                if (!TryParsePbkdf2Hash(storedHash, out iterations, out keyLength, out expectedPbkdf2))
                {
                    return false;
                }
                byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
                byte[] actualPbkdf2 = DeriveKey(passwordBytes, salt, iterations, keyLength);
                return CompareConstantTime(actualPbkdf2, expectedPbkdf2);
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static bool RequiresUpgrade(string storedHash)
        {
            if (string.IsNullOrEmpty(storedHash))
            {
                return false;
            }
            try
            {
                string[] parts = storedHash.Split('$');
                if (parts.Length == 1)
                {
                    return IsHex(storedHash, DerivedKeyLength * 2);
                }
                int iterations;
                int keyLength;
                byte[] ignored;
                if (!TryParsePbkdf2Hash(storedHash, out iterations, out keyLength, out ignored))
                {
                    return false;
                }
                return iterations < GetConfiguredIterations() || keyLength != DerivedKeyLength;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool TryParsePbkdf2Hash(string storedHash, out int iterations, out int keyLength, out byte[] hash)
        {
            iterations = 0;
            keyLength = 0;
            hash = null;
            string[] parts = storedHash.Split('$');
            if (parts.Length != 4 || parts[0] != Algorithm)
            {
                return false;
            }
            if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations) ||
                !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out keyLength))
            {
                return false;
            }
            if (iterations < 1 || iterations > MaxIterations || keyLength < 16 || keyLength > 64)
            {
                return false;
            }
            if (!IsHex(parts[3], keyLength * 2))
            {
                return false;
            }
            hash = HexToBytes(parts[3], keyLength);
            return true;
        }

        private static byte[] ComputeLegacyHash(string password, byte[] salt)
        {
            byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
            byte[] input = new byte[salt.Length + passwordBytes.Length];
            Buffer.BlockCopy(salt, 0, input, 0, salt.Length);
            Buffer.BlockCopy(passwordBytes, 0, input, salt.Length, passwordBytes.Length);
            using (SHA256 sha = SHA256.Create())
            {
                return sha.ComputeHash(input);
            }
        }

        private static byte[] DeriveKey(byte[] password, byte[] salt, int iterations, int keyLength)
        {
            using (HMACSHA256 hmac = new HMACSHA256(password))
            {
                byte[] result = new byte[keyLength];
                int offset = 0;
                uint blockIndex = 1;
                while (offset < keyLength)
                {
                    byte[] saltBlock = new byte[salt.Length + 4];
                    Buffer.BlockCopy(salt, 0, saltBlock, 0, salt.Length);
                    saltBlock[salt.Length] = (byte)(blockIndex >> 24);
                    saltBlock[salt.Length + 1] = (byte)(blockIndex >> 16);
                    saltBlock[salt.Length + 2] = (byte)(blockIndex >> 8);
                    saltBlock[salt.Length + 3] = (byte)blockIndex;
                    byte[] u = hmac.ComputeHash(saltBlock);
                    byte[] t = (byte[])u.Clone();
                    for (int round = 1; round < iterations; round++)
                    {
                        u = hmac.ComputeHash(u);
                        for (int index = 0; index < t.Length; index++)
                        {
                            t[index] ^= u[index];
                        }
                    }
                    int copyLength = Math.Min(t.Length, keyLength - offset);
                    Buffer.BlockCopy(t, 0, result, offset, copyLength);
                    offset += copyLength;
                    blockIndex++;
                }
                return result;
            }
        }

        private static bool CompareConstantTime(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }
            int difference = 0;
            for (int index = 0; index < left.Length; index++)
            {
                difference |= left[index] ^ right[index];
            }
            return difference == 0;
        }

        private static string BytesToHex(byte[] bytes)
        {
            StringBuilder text = new StringBuilder(bytes.Length * 2);
            foreach (byte value in bytes)
            {
                text.Append(value.ToString("X2", CultureInfo.InvariantCulture));
            }
            return text.ToString();
        }

        private static byte[] HexToBytes(string hex, int expectedLength)
        {
            if (!IsHex(hex, expectedLength * 2))
            {
                throw new FormatException("Invalid hexadecimal value.");
            }
            byte[] bytes = new byte[expectedLength];
            for (int index = 0; index < bytes.Length; index++)
            {
                bytes[index] = Convert.ToByte(hex.Substring(index * 2, 2), 16);
            }
            return bytes;
        }

        private static bool IsHex(string value, int expectedLength)
        {
            if (value == null || value.Length != expectedLength)
            {
                return false;
            }
            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                bool valid = (character >= '0' && character <= '9') ||
                    (character >= 'A' && character <= 'F') ||
                    (character >= 'a' && character <= 'f');
                if (!valid)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
