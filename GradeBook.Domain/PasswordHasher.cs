using System.Security.Cryptography; 

namespace GradeBook.Domain
{
    public static class PasswordHasher
    {
        /// <summary>
        /// 1. Generates a random 16-byte salt for each password to ensure that identical passwords have different hashes.
        /// 2. Passwords are hashed using PBKDF2 with SHA-256, 100,000 times, and a 32-byte hash length to enhance security against brute-force attacks.
        /// 3. Salt and hash are stored together in a single string, separated by a dot, for easy retrieval and verification.
        /// </summary>
        /// <param name="password">The password to hash.</param>
        /// <returns>The hashed password.</returns>
        public static string Hash(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
        }

        /// <summary>
        /// Divides the stored password into salt and hash, then recomputes the hash using the provided password and the extracted salt. 
        /// Finally, it compares the computed hash with the stored hash in a time-constant manner to prevent timing attacks.
        /// </summary>
        /// <param name="password">The password to verify.</param>
        /// <param name="stored">The stored password hash.</param>
        /// <returns><c>true</c> if the password is correct; otherwise, <c>false</c>.</returns>
        public static bool Verify(string password, string stored)
        {
            var parts = stored.Split('.');
            if (parts.Length != 2) return false;
            var salt = Convert.FromBase64String(parts[0]);
            var expected = Convert.FromBase64String(parts[1]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }

    }
}
