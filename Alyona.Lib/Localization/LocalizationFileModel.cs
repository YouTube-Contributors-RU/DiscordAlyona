namespace Alyona.Lib.Localization
{
    public class LocalizationFileModel
    {
        public required string MainLanguageCode { get; set; }
        public required LocalizationModel[] Localizations { get; set; }
    }
}
