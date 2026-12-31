using Alyona.Lib.Cryptography;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Alyona.Lib.Configuration
{
    public class TokenManager
    {
        private const int SaltSize = 16;
        private readonly string _vaultFilePath;
        private readonly string _instanceKeyPath;

        private Dictionary<string, string> _tokens = new(StringComparer.OrdinalIgnoreCase);
        private bool _isLoaded;

        public TokenManager(string storageDirectory, string vaultFileName = "tokens.vault")
        {
            if (string.IsNullOrWhiteSpace(storageDirectory))
                throw new ArgumentException("The directory path cannot be empty.", nameof(storageDirectory));

            Directory.CreateDirectory(storageDirectory);
            _vaultFilePath = Path.Combine(storageDirectory, vaultFileName);
            _instanceKeyPath = Path.Combine(storageDirectory, ".instance_key");
        }

        public void Load()
        {
            if (!File.Exists(_vaultFilePath))
            {
                _tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                _isLoaded = true;
                Save();
                return;
            }

            byte[] fileBytes = File.ReadAllBytes(_vaultFilePath);

            if (fileBytes.Length <= SaltSize)
                throw new CryptographicException("The token storage file is corrupted.");

            byte[] salt = fileBytes.AsSpan(0, SaltSize).ToArray();
            ReadOnlySpan<byte> encryptedPayload = fileBytes.AsSpan(SaltSize);

            byte[] key = DeriveKey(salt);
            byte[] plainJsonBytes = [];

            try
            {
                plainJsonBytes = SymmetricCipher.Decrypt(encryptedPayload, key);
                var loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(plainJsonBytes);

                _tokens = loaded is not null
                    ? new Dictionary<string, string>(loaded, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                _isLoaded = true;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(plainJsonBytes);
            }
        }

        public void Save()
        {
            EnsureLoaded();

            byte[] salt = RandomHelper.GenerateBytes(SaltSize);
            byte[] key = DeriveKey(salt);
            byte[] jsonBytes = JsonSerializer.SerializeToUtf8Bytes(_tokens);

            try
            {
                byte[] encryptedPayload = SymmetricCipher.Encrypt(jsonBytes, key);

                byte[] filePackage = new byte[SaltSize + encryptedPayload.Length];
                Buffer.BlockCopy(salt, 0, filePackage, 0, SaltSize);
                Buffer.BlockCopy(encryptedPayload, 0, filePackage, SaltSize, encryptedPayload.Length);

                WriteAllBytesSafe(_vaultFilePath, filePackage);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(jsonBytes);
            }
        }

        public void SetToken(string id, string token)
        {
            EnsureLoaded();

            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("The token identifier cannot be empty.", nameof(id));
            if (token is null)
                throw new ArgumentNullException(nameof(token));

            _tokens[id] = token;
        }

        public string? GetToken(string id)
        {
            EnsureLoaded();
            return _tokens.TryGetValue(id, out var token) ? token : null;
        }

        public bool RemoveToken(string id)
        {
            EnsureLoaded();
            return _tokens.Remove(id);
        }

        public IReadOnlyCollection<string> GetTokenIds()
        {
            EnsureLoaded();
            return _tokens.Keys;
        }

        public bool Contains(string id)
        {
            EnsureLoaded();
            return _tokens.ContainsKey(id);
        }

        private byte[] DeriveKey(byte[] salt)
        {
            byte[] instanceSecret = GetOrCreateInstanceSecret();
            string machineFingerprint = CollectMachineFingerprint();

            string combinedMaterial = $"{Convert.ToBase64String(instanceSecret)}|{machineFingerprint}";
            CryptographicOperations.ZeroMemory(instanceSecret);

            var passHasher = new PasswordHasher(SaltSize);
            return passHasher.DeriveKey(combinedMaterial, salt, keyBytes: 32);
        }

        private static string CollectMachineFingerprint()
        {
            var sb = new StringBuilder();

            sb.Append(Environment.MachineName).Append('|');
            sb.Append(Environment.UserName).Append('|');
            sb.Append(Environment.UserDomainName).Append('|');
            sb.Append(Environment.ProcessorCount).Append('|');
            sb.Append(Environment.Is64BitOperatingSystem).Append('|');
            sb.Append(RuntimeInformation.OSArchitecture).Append('|');
            sb.Append(RuntimeInformation.ProcessArchitecture).Append('|');
            sb.Append(Environment.OSVersion.Platform).Append('|');
            sb.Append(Environment.SystemDirectory).Append('|');

            string osSpecificId = GetOsSpecificMachineId();
            if (!string.IsNullOrEmpty(osSpecificId))
                sb.Append(osSpecificId);

            return sb.ToString();
        }

        private static string GetOsSpecificMachineId()
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                    using var key = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
                    return key?.GetValue("MachineGuid")?.ToString() ?? string.Empty;
                }

                if (OperatingSystem.IsLinux())
                {
                    if (File.Exists("/etc/machine-id"))
                        return File.ReadAllText("/etc/machine-id").Trim();

                    if (File.Exists("/var/lib/dbus/machine-id"))
                        return File.ReadAllText("/var/lib/dbus/machine-id").Trim();
                }

                if (OperatingSystem.IsMacOS())
                    return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }
            catch { }

            return string.Empty;
        }

        private byte[] GetOrCreateInstanceSecret()
        {
            if (File.Exists(_instanceKeyPath))
                return File.ReadAllBytes(_instanceKeyPath);

            byte[] secret = RandomHelper.GenerateBytes(32);
            WriteAllBytesSafe(_instanceKeyPath, secret);
            return secret;
        }

        private static void WriteAllBytesSafe(string filePath, byte[] data)
        {
            string tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";

            try
            {
                File.WriteAllBytes(tempPath, data);

                if (!OperatingSystem.IsWindows())
                    File.SetUnixFileMode(tempPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);

                File.Move(tempPath, filePath, overwrite: true);
            }
            catch
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
                throw;
            }
        }

        private void EnsureLoaded()
        {
            if (!_isLoaded)
                throw new InvalidOperationException("TokenManager is not loaded.");
        }
    }
}