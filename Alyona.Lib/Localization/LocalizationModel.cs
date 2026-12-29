namespace Alyona.Lib.Localization
{
    public class LocalizationModel
    {
        public required string LanguageCode { get; set; }
        public required Dictionary<long, string> DictionaryOfPhrases { get; set; }
    }
}
