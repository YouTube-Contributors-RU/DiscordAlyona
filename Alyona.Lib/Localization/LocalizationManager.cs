using System.Text;
using System.Text.Json;

namespace Alyona.Lib.Localization
{
    public class LocalizationManager
    {
        private LocalizationFileModel? _localizationModel;
        private readonly Dictionary<string, LocalizationModel> _languagesMap = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, long> _mainPhraseToId = new(StringComparer.Ordinal);

        private readonly string _fileName;
        private string _languageCode;
        private bool _isInitialized;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public LocalizationManager(string localizationDirectory, string fileName, string languageCode)
        {
            if (string.IsNullOrWhiteSpace(localizationDirectory))
                throw new ArgumentException("The directory path cannot be empty.", nameof(localizationDirectory));

            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("The file name cannot be empty.", nameof(fileName));

            Directory.CreateDirectory(localizationDirectory);
            _fileName = Path.Combine(localizationDirectory, fileName);
            _languageCode = languageCode ?? throw new ArgumentNullException(nameof(languageCode));
        }

        public void Initialize()
        {
            if (!File.Exists(_fileName))
            {
                _localizationModel = new LocalizationFileModel
                {
                    MainLanguageCode = _languageCode,
                    Localizations =
                    [
                        new LocalizationModel
                        {
                            LanguageCode = _languageCode,
                            DictionaryOfPhrases = new Dictionary<long, string>()
                        }
                    ]
                };

                string defaultJson = JsonSerializer.Serialize(_localizationModel, JsonOptions);
                WriteAllTextSafe(_fileName, defaultJson);
            }
            else
            {
                string json = File.ReadAllText(_fileName, Encoding.UTF8);
                _localizationModel = JsonSerializer.Deserialize<LocalizationFileModel>(json, JsonOptions)
                    ?? throw new InvalidOperationException("Failed to deserialize the localization file.");
            }

            _languagesMap.Clear();
            foreach (var loc in _localizationModel.Localizations)
            {
                _languagesMap[loc.LanguageCode] = loc;
            }

            _mainPhraseToId.Clear();
            if (_languagesMap.TryGetValue(_localizationModel.MainLanguageCode, out var mainLoc))
            {
                foreach (var pair in mainLoc.DictionaryOfPhrases)
                    _mainPhraseToId.TryAdd(pair.Value, pair.Key);
            }
            else
            {
                throw new InvalidOperationException(
                    $"The main language `{_localizationModel.MainLanguageCode}` was not found in the list of Localizations.");
            }

            _isInitialized = true;
        }

        public void SetLanguageCode(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
                throw new ArgumentException("The language code cannot be empty.", nameof(languageCode));

            _languageCode = languageCode;
        }

        public string? GetPhrase(string phrase) => GetPhrase(phrase, _languageCode);

        public string? GetPhrase(string phrase, string languageCode)
        {
            EnsureInitialized();

            if (string.IsNullOrEmpty(phrase))
                return null;

            if (string.IsNullOrWhiteSpace(languageCode))
                languageCode = _localizationModel!.MainLanguageCode;

            if (string.Equals(languageCode, _localizationModel!.MainLanguageCode, StringComparison.OrdinalIgnoreCase))
                return phrase;

            if (!_mainPhraseToId.TryGetValue(phrase, out long phraseId))
                return phrase;

            if (_languagesMap.TryGetValue(languageCode, out var targetLoc)
                && targetLoc.DictionaryOfPhrases.TryGetValue(phraseId, out var translated))
                return translated;

            return phrase;
        }

        public string? GetPhrase(long phraseId) => GetPhrase(phraseId, _languageCode);

        public string? GetPhrase(long phraseId, string languageCode)
        {
            EnsureInitialized();

            if (string.IsNullOrWhiteSpace(languageCode))
                languageCode = _localizationModel!.MainLanguageCode;

            if (_languagesMap.TryGetValue(languageCode, out var currentLoc)
                && currentLoc.DictionaryOfPhrases.TryGetValue(phraseId, out var translated))
                return translated;

            if (_languagesMap.TryGetValue(_localizationModel!.MainLanguageCode, out var mainLoc)
                && mainLoc.DictionaryOfPhrases.TryGetValue(phraseId, out var mainTranslated))
                return mainTranslated;

            return null;
        }

        public IReadOnlyCollection<string> GetAvailableLanguages()
        {
            EnsureInitialized();
            return _languagesMap.Keys;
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

        private void EnsureInitialized()
        {
            if (!_isInitialized || _localizationModel is null)
                throw new InvalidOperationException("LocalizationManager is not initialized.");
        }
    }
}