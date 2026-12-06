using System;
using System.Security.Cryptography;

namespace CapaNegocio
{
    // Stored format: PBKDF2$iterations$salt$hash (salt and hash in Base64).
    // Any other value is a legacy plain text password that is upgraded when the user logs in.
    public static class PasswordHasher
    {
        private const string Prefix = "PBKDF2";
        private const int Iterations = 100000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        public static string Hash(string password)
        {
            byte[] salt = new byte[SaltSize];
            using (RandomNumberGenerator random = RandomNumberGenerator.Create())
            {
                random.GetBytes(salt);
            }

            return string.Join("$", Prefix, Iterations.ToString(), Convert.ToBase64String(salt),
                Convert.ToBase64String(Derive(password, salt, Iterations, HashSize)));
        }

        public static bool IsHash(string stored)
        {
            return stored != null && stored.StartsWith(Prefix + "$", StringComparison.Ordinal);
        }

        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(stored))
                return false;

            if (!IsHash(stored))
                return string.Equals(password, stored, StringComparison.Ordinal);

            string[] parts = stored.Split('$');
            if (parts.Length != 4 || !int.TryParse(parts[1], out int iterations) || iterations <= 0)
                return false;

            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expected = Convert.FromBase64String(parts[3]);
                if (expected.Length != HashSize)
                    return false;

                byte[] actual = Derive(password, salt, iterations, expected.Length);

                // Compare every byte so the elapsed time does not reveal where they differ
                int difference = 0;
                for (int i = 0; i < expected.Length; i++)
                    difference |= expected[i] ^ actual[i];

                return difference == 0;
            }
            catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
            {
                return false;
            }
        }

        private static byte[] Derive(string password, byte[] salt, int iterations, int length)
        {
            using (var derive = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return derive.GetBytes(length);
            }
        }
    }
}
