using System.Security.Cryptography;
using System.Text;

namespace Alyona.Lib.Cryptography
{
    public class AsymmetricCrypto
    {
        public static (string PublicKeyPem, string PrivateKeyPem) GenerateRsaKeyPair(int keySizeInBits = 2048)
        {
            using var rsa = RSA.Create(keySizeInBits);
            return (rsa.ExportRSAPublicKeyPem(), rsa.ExportPkcs8PrivateKeyPem());
        }

        public static byte[] EncryptWithPublicKey(byte[] data, string publicKeyPem)
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(publicKeyPem);
            return rsa.Encrypt(data, RSAEncryptionPadding.OaepSHA256);
        }

        public static byte[] DecryptWithPrivateKey(byte[] encryptedData, string privateKeyPem)
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(privateKeyPem);
            return rsa.Decrypt(encryptedData, RSAEncryptionPadding.OaepSHA256);
        }

        public static (string PublicKeyPem, string PrivateKeyPem) GenerateSigningKeyPair()
        {
            using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            return (ecdsa.ExportSubjectPublicKeyInfoPem(), ecdsa.ExportPkcs8PrivateKeyPem());
        }

        public static string SignData(string message, string privateKeyPem)
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(privateKeyPem);
            byte[] signature = ecdsa.SignData(Encoding.UTF8.GetBytes(message), HashAlgorithmName.SHA256);
            return Convert.ToBase64String(signature);
        }

        public static bool VerifySignature(string message, string base64Signature, string publicKeyPem)
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(publicKeyPem);
            byte[] signature = Convert.FromBase64String(base64Signature);
            return ecdsa.VerifyData(Encoding.UTF8.GetBytes(message), signature, HashAlgorithmName.SHA256);
        }
    }
}
