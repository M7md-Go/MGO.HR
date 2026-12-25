using System;
using System.Security.Cryptography;
using System.Text;
using HR.Helpers;

namespace HR.Tests
{
    /// <summary>
    /// PasswordHasher (S-02) tests: PBKDF2 roundtrip, versioned storage format,
    /// iteration clamping, legacy SHA-256 v1 verification and constant-time
    /// rejection paths. Mirrors the v1 algorithm documented in the class so the
    /// gradual upgrade path is exercised without a database.
    /// </summary>
    internal static class PasswordHasherTests
    {
        internal static void RunAll()
        {
            TestRunner.Run("P01 hash/verify roundtrip and wrong password rejection", P01Roundtrip);
            TestRunner.Run("P02 versioned PBKDF2-HMAC-SHA256 format", P02VersionedFormat);
            TestRunner.Run("P03 iteration clamping keeps previous value", P03IterationsClamp);
            TestRunner.Run("P04 IsLegacyHash detection", P04IsLegacyHash);
            TestRunner.Run("P05 legacy SHA-256 v1 verification", P05LegacyVerify);
            TestRunner.Run("P06 per-password salt uniqueness", P06SaltUniqueness);
            TestRunner.Run("P07 corrupted hashes rejected without crash", P07CorruptedHash);
        }

        private static void P01Roundtrip()
        {
            string salt = PasswordHasher.NewSalt();
            string hash = PasswordHasher.Hash("S3cret-P@ss", salt);

            Check.True(PasswordHasher.Verify("S3cret-P@ss", salt, hash), "correct password verifies");
            Check.True(!PasswordHasher.Verify("s3cret-pass", salt, hash), "wrong password rejected");
            Check.True(!PasswordHasher.Verify(null, salt, hash), "null password rejected");
            Check.True(!PasswordHasher.Verify("S3cret-P@ss", PasswordHasher.NewSalt(), hash), "different salt rejected");
        }

        private static void P02VersionedFormat()
        {
            int original = PasswordHasher.Iterations;
            try
            {
                PasswordHasher.Iterations = 5000;
                string salt = PasswordHasher.NewSalt();
                string hash = PasswordHasher.Hash("password", salt);

                Check.True(hash.StartsWith("PBKDF2-SHA256$", StringComparison.Ordinal), "current algorithm prefix");
                Check.True(hash.Contains("PBKDF2-SHA256$5000$32$"), "iteration count and key length embedded");
                Check.True(hash.Length > "PBKDF2-SHA256$5000$32$".Length, "hash body present");
                Check.True(PasswordHasher.Verify("password", salt, hash), "verifies with embedded iterations");
            }
            finally
            {
                PasswordHasher.Iterations = original;
            }
        }

        private static void P03IterationsClamp()
        {
            int original = PasswordHasher.Iterations;
            try
            {
                PasswordHasher.Iterations = 5000;
                PasswordHasher.Iterations = 999;
                Check.Equal(5000, PasswordHasher.Iterations, "below minimum keeps previous");
                PasswordHasher.Iterations = 10000001;
                Check.Equal(5000, PasswordHasher.Iterations, "above maximum keeps previous");
                PasswordHasher.Iterations = 12000;
                Check.Equal(12000, PasswordHasher.Iterations, "in-range value accepted");
            }
            finally
            {
                PasswordHasher.Iterations = original;
            }
        }

        private static void P04IsLegacyHash()
        {
            Check.True(PasswordHasher.IsLegacyHash("A1B2C3D4"), "legacy hex detected");
            Check.True(!PasswordHasher.IsLegacyHash("PBKDF2$10000$A1B2C3D4"), "v2 format not legacy");
            Check.True(!PasswordHasher.IsLegacyHash(null), "null not legacy");
            Check.True(!PasswordHasher.IsLegacyHash(""), "empty not legacy");
        }

        private static void P05LegacyVerify()
        {
            string salt = PasswordHasher.NewSalt();
            string legacy = LegacyHash("OldPassword", salt);

            Check.True(PasswordHasher.IsLegacyHash(legacy), "legacy format detected");
            Check.True(PasswordHasher.Verify("OldPassword", salt, legacy), "legacy password verifies");
            Check.True(!PasswordHasher.Verify("wrong", salt, legacy), "legacy wrong password rejected");

            string upgradeSalt = PasswordHasher.NewSalt();
            string upgraded = PasswordHasher.Hash("OldPassword", upgradeSalt);
            Check.True(PasswordHasher.Verify("OldPassword", upgradeSalt, upgraded), "same password verifies after upgrade");
        }

        private static void P06SaltUniqueness()
        {
            string salt1 = PasswordHasher.NewSalt();
            string salt2 = PasswordHasher.NewSalt();

            Check.True(salt1 != salt2, "two salts differ");
            Check.Equal(64, salt1.Length, "32-byte salt as 64 hex chars");

            string hash1 = PasswordHasher.Hash("same-password", salt1);
            string hash2 = PasswordHasher.Hash("same-password", salt2);
            Check.True(hash1 != hash2, "same password with different salts hashes differently");
        }

        private static void P07CorruptedHash()
        {
            string salt = PasswordHasher.NewSalt();

            Check.True(!PasswordHasher.Verify("x", salt, "PBKDF2$abc$zz"), "unparseable iterations rejected");
            Check.True(!PasswordHasher.Verify("x", salt, "PBKDF2$999$ABCD"), "iterations below minimum rejected");
            Check.True(!PasswordHasher.Verify("x", salt, "PBKDF2$10000$"), "empty hash body rejected");
            Check.True(!PasswordHasher.Verify("x", salt, "garbage"), "garbage hash rejected without crash");
        }

        private static string LegacyHash(string password, string saltHex)
        {
            byte[] salt = HexToBytes(saltHex);
            byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
            byte[] input = new byte[salt.Length + passwordBytes.Length];
            Array.Copy(salt, input, salt.Length);
            Array.Copy(passwordBytes, 0, input, salt.Length, passwordBytes.Length);
            using (SHA256 sha = SHA256.Create())
            {
                return BytesToHex(sha.ComputeHash(input));
            }
        }

        private static string BytesToHex(byte[] bytes)
        {
            StringBuilder text = new StringBuilder(bytes.Length * 2);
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
