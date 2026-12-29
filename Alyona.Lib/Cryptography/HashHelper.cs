using System.Security.Cryptography;
using System.Text;

namespace Alyona.Lib.Cryptography
{
    public class HashHelper
    {
        public static string ComputeSha256(string input)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            byte[] hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static string ComputeSha256(Stream stream)
        {
            byte[] hash = SHA256.HashData(stream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static string ComputeSha512(string input)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            byte[] hash = SHA512.HashData(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static string ComputeHmacSha256(string input, byte[] key)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            byte[] hash = HMACSHA256.HashData(key, bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static bool VerifyHash(string hexHash1, string hexHash2)
        {
            byte[] b1 = Convert.FromHexString(hexHash1);
            byte[] b2 = Convert.FromHexString(hexHash2);
            return CryptographicOperations.FixedTimeEquals(b1, b2);
        }
    }
}
