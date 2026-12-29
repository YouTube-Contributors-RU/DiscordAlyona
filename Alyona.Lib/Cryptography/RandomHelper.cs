using System.Security.Cryptography;

namespace Alyona.Lib.Cryptography
{
    public class RandomHelper
    {
        private const string UrlSafeAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

        public static string GenerateToken(int length = 32) => RandomNumberGenerator.GetString(UrlSafeAlphabet, length);

        public static byte[] GenerateBytes(int count) => RandomNumberGenerator.GetBytes(count);
    }
}
