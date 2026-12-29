using System.Security.Cryptography;
using System.Text;

namespace Alyona.Lib.Cryptography
{
    public class PasswordHasher
    {
        private readonly int SaltSize;
        private readonly int KeySize;
        private readonly int Iterations;
        private readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

        public PasswordHasher(int saltSize = 16, int keySize = 32, int iterations = 300_000)
        {
            SaltSize = saltSize; 
            KeySize = keySize;
            Iterations = iterations;
        }

        public string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                Iterations,
                Algorithm,
                KeySize
            );

            return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        public bool VerifyPassword(string password, string storedHash)
        {
            string[] parts = storedHash.Split('.');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int iterations))
                return false;

            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] expectedHash = Convert.FromBase64String(parts[2]);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                iterations,
                Algorithm,
                expectedHash.Length
            );

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        public byte[] DeriveKey(string password, byte[] salt, int keyBytes = 32)
        {
            return Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                Iterations,
                Algorithm,
                keyBytes
            );
        }
    }
}
