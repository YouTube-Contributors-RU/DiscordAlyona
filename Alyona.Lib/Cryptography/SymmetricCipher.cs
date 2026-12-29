using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Alyona.Lib.Cryptography
{
    public class SymmetricCipher
    {
        private const int NonceSize = 12;
        private const int TagSize = 16;

        public static byte[] GenerateKey() => RandomNumberGenerator.GetBytes(32);

        public static byte[] Encrypt(ReadOnlySpan<byte> plainData, ReadOnlySpan<byte> key, ReadOnlySpan<byte> associatedData = default)
        {
            if (key.Length != 32)
                throw new ArgumentException("The key must be 32 bytes long.", nameof(key));

            byte[] result = new byte[NonceSize + TagSize + plainData.Length];
            Span<byte> nonce = result.AsSpan(0, NonceSize);
            Span<byte> tag = result.AsSpan(NonceSize, TagSize);
            Span<byte> cipherText = result.AsSpan(NonceSize + TagSize);

            RandomNumberGenerator.Fill(nonce);

            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, plainData, cipherText, tag, associatedData);

            return result;
        }

        public static byte[] Decrypt(ReadOnlySpan<byte> encryptedPackage, ReadOnlySpan<byte> key, ReadOnlySpan<byte> associatedData = default)
        {
            if (encryptedPackage.Length < NonceSize + TagSize)
                throw new CryptographicException("Incorrect format of encrypted data.");

            ReadOnlySpan<byte> nonce = encryptedPackage[..NonceSize];
            ReadOnlySpan<byte> tag = encryptedPackage.Slice(NonceSize, TagSize);
            ReadOnlySpan<byte> cipherText = encryptedPackage[(NonceSize + TagSize)..];

            byte[] plainData = new byte[cipherText.Length];

            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, cipherText, tag, plainData, associatedData);

            return plainData;
        }

        public static string EncryptString(string plainText, byte[] key)
        {
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
            try
            {
                return Convert.ToBase64String(Encrypt(plainBytes, key));
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plainBytes);
            }
        }

        public static string DecryptString(string base64Cipher, byte[] key)
        {
            byte[] package = Convert.FromBase64String(base64Cipher);
            byte[] plainBytes = Decrypt(package, key);
            try
            {
                return Encoding.UTF8.GetString(plainBytes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plainBytes);
            }
        }
    }
}
