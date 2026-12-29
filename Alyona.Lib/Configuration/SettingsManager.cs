using System.Text;
using System.Text.Json;

namespace Alyona.Lib.Configuration
{
    public class SettingsManager<T> where T : class, new()
    {
        private readonly string _filePath;
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public T Current { get; private set; } = new();

        public SettingsManager(string storageDirectory, string fileName = "settings.json")
        {
            if (string.IsNullOrWhiteSpace(storageDirectory))
                throw new ArgumentException("The directory path cannot be empty.", nameof(storageDirectory));

            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("The file name cannot be empty.", nameof(fileName));

            Directory.CreateDirectory(storageDirectory);
            _filePath = Path.Combine(storageDirectory, fileName);
        }

        public T Load()
        {
            if (!File.Exists(_filePath))
            {
                Current = new T();
                Save();
                return Current;
            }

            try
            {
                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                Current = JsonSerializer.Deserialize<T>(json, JsonOptions) ?? new T();
            }
            catch (JsonException)
            {
                Current = new T();
                Save();
            }

            return Current;
        }

        public void Save()
        {
            string json = JsonSerializer.Serialize(Current, JsonOptions);
            WriteAllTextSafe(_filePath, json);
        }

        public void Update(Action<T> updateAction)
        {
            ArgumentNullException.ThrowIfNull(updateAction);
            updateAction(Current);
            Save();
        }

        public void Reset()
        {
            Current = new T();
            Save();
        }

        private static void WriteAllTextSafe(string filePath, string content)
        {
            string tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";

            try
            {
                File.WriteAllText(tempPath, content, Encoding.UTF8);
                File.Move(tempPath, filePath, overwrite: true);
            }
            catch
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
                throw;
            }
        }
    }
}