using Alyona.Lib.Logger;
using Alyona.Lib.Configuration;
using Alyona.Lib.Localization;
using Alyona.Server.Models;

namespace Alyona.Server
{
    internal static class AppContext
    {
        public static AppLogger Logger { get; private set; } = null;
        public static SettingsManager<AppSettings> ApplicationSettings { get; private set; } = null;
        public static LocalizationManager Localization { get; private set; } = null;
        public static TokenManager Tokens { get; private set; } = null;

        private static bool _isInitialized;

        public static void Initialize()
        {
            if (_isInitialized)
                return;

            // Emergency Shutdown Code
            int emergencyShutdownCode = 100;

            try
            {
                // Logger
                {
                    // Emergency Shutdown Code = 100

                    // Private const settings
                    const string logDirectory = "";
                    const string logFilePrefix = "";
                    const ELogOutputFormat outputFormat = ELogOutputFormat.JsonLines;
                    const bool writeToConsole = true;

                    InitializeLogger(
                        logDirectory: logDirectory,
                        logFilePrefix: logFilePrefix,
                        outputFormat: outputFormat,
                        writeToConsole: writeToConsole
                    );
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[CRT] An error occurred during initialization. More details: " + ex.Message);
                Emergency.Shutdown(emergencyShutdownCode);
            }

            try 
            {
                // Application Settings
                {
                    emergencyShutdownCode++;
                    // Emergency Shutdown Code = 101

                    // Private const settings
                    const string storageDirectory = "settings";
                    const string fileName = "alyona.json";

                    InitializeApplicationSettings(
                        storageDirectory: storageDirectory,
                        fileName: fileName
                    );
                }

                // Localization
                {
                    emergencyShutdownCode++;
                    // Emergency Shutdown Code = 102

                    // Private const settings
                    const string localizationDirectory = "localization";
                    const string fileName = "alyona.json";
                    const string defaultLanguageCode = "en";

                    InitializeLocalization(
                        localizationDirectory: localizationDirectory,
                        fileName: fileName,
                        languageCode: ApplicationSettings.Current.LanguageCode ?? defaultLanguageCode
                    );
                }

                // Tokens
                {
                    emergencyShutdownCode++;
                    // Emergency Shutdown Code = 103

                    // Private const settings
                    const string directoryName = "DiscordAlyona";
                    const string vaultFileName = "tokens.vault";

                    InitializeTokens(
                        directoryName: directoryName,
                        vaultFileName: vaultFileName
                    );
                }

                _isInitialized = true;
            }
            catch (Exception ex)
            {
                Logger.Critical("An error occurred during the initialization of the core modules.", ex);
                Emergency.Shutdown(emergencyShutdownCode);
            }
            }

        private static void InitializeLogger(string logDirectory, string logFilePrefix, ELogOutputFormat outputFormat, bool writeToConsole)
        {
            var logger = new AppLogger(
                logDirectory: logDirectory,
                logFilePrefix: logFilePrefix,

                #if DEBUG
                    isDebug: true,
                #else
                    isDebug: false,
                #endif

                outputFormat: outputFormat,
                writeToConsole: writeToConsole,

                #if DEBUG
                    minimumLevel: ELogLevel.Trace
                #else
                    minimumLevel: ELogLevel.Info
                #endif
            );

            Logger = logger;
        }

        private static void InitializeApplicationSettings(string storageDirectory, string fileName)
        {
            var appSettings = new SettingsManager<AppSettings>(
                storageDirectory: storageDirectory,
                fileName: fileName
            );

            appSettings.Load();

            ApplicationSettings = appSettings;
        }

        private static void InitializeLocalization(string localizationDirectory, string fileName, string languageCode)
        {
            var localization = new LocalizationManager(
                localizationDirectory: localizationDirectory,
                fileName: fileName,
                languageCode: languageCode
            );

            localization.Initialize();

            Localization = localization;
        }

        private static void InitializeTokens(string directoryName, string vaultFileName)
        {
            var tokens = new TokenManager(
                storageDirectory: Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), directoryName),
                vaultFileName: vaultFileName
            );

            tokens.Load();

            Tokens = tokens;
        }
    }
}
