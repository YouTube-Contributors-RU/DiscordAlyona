using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Alyona.Lib.Configuration
{
    public class ScopedSettingsManager<TKey, TValue> 
        where TKey : notnull 
        where TValue : class, new()
    {
        private readonly string _storageDirectory;
        private readonly Func<TKey, string> _fileNameResolver;
        private readonly ConcurrentDictionary<TKey, TValue> _cache = new();
        private readonly ConcurrentDictionary<TKey, object> _locks = new();

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public ScopedSettingsManager(string storageDirectory, Func<TKey, string>? fileNameResolver = null)
        {
            if (string.IsNullOrWhiteSpace(storageDirectory))
                throw new ArgumentException("The directory path cannot be empty.", nameof(storageDirectory));

            _storageDirectory = storageDirectory;
            _fileNameResolver = fileNameResolver ?? DefaultFileNameResolver;
            Directory.CreateDirectory(_storageDirectory);
        }

        public TValue Get(TKey key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return _cache.GetOrAdd(key, LoadFromDisk);
        }

        public TValue Update(TKey key, Action<TValue> updateAction)
        {
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(updateAction);

            object keyLock = _locks.GetOrAdd(key, _ => new object());
            lock (keyLock)
            {
                TValue settings = Get(key);
                updateAction(settings);
                SaveToDisk(key, settings);
                return settings;
            }
        }

        public void Save(TKey key)
        {
            ArgumentNullException.ThrowIfNull(key);

            if (!_cache.TryGetValue(key, out TValue? settings))
                return;

            object keyLock = _locks.GetOrAdd(key, _ => new object());
            lock (keyLock)
            {
                SaveToDisk(key, settings);
            }
        }

        public bool Delete(TKey key)
        {
            ArgumentNullException.ThrowIfNull(key);

            object keyLock = _locks.GetOrAdd(key, _ => new object());
            lock (keyLock)
            {
                _cache.TryRemove(key, out _);
                string filePath = GetFilePath(key);

                if (!File.Exists(filePath))
                    return false;

                File.Delete(filePath);
                return true;
            }
        }

        public bool Exists(TKey key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return _cache.ContainsKey(key) || File.Exists(GetFilePath(key));
        }

        public void ClearCache() => _cache.Clear();

        private TValue LoadFromDisk(TKey key)
        {
            string filePath = GetFilePath(key);
            if (!File.Exists(filePath))
            {
                var defaults = new TValue();
                SaveToDisk(key, defaults);
                return defaults;
            }

            try
            {
                string json = File.ReadAllText(filePath, Encoding.UTF8);
                return JsonSerializer.Deserialize<TValue>(json, JsonOptions) ?? new TValue();
            }
            catch (JsonException)
            {
                var defaults = new TValue();
                SaveToDisk(key, defaults);
                return defaults;
            }
        }

        private void SaveToDisk(TKey key, TValue settings)
        {
            string filePath = GetFilePath(key);
            string tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
            string json = JsonSerializer.Serialize(settings, JsonOptions);

            try
            {
                File.WriteAllText(tempPath, json, Encoding.UTF8);
                File.Move(tempPath, filePath, overwrite: true);
            }
            catch
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
                throw;
            }
        }

        private string GetFilePath(TKey key)
        {
            string safeName = SanitizeFileName(_fileNameResolver(key));
            return Path.Combine(_storageDirectory, $"{safeName}.json");
        }

        private static string DefaultFileNameResolver(TKey key) => key.ToString() ?? string.Empty;

        private static string SanitizeFileName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                throw new ArgumentException("The filename for the key cannot be empty.");

            char[] invalidChars = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(rawName.Length);

            foreach (char c in rawName)
            {
                sb.Append(Array.IndexOf(invalidChars, c) >= 0 ? '_' : c);
            }

            return sb.ToString();
        }
    }
}