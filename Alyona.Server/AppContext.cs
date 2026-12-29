using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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


        private static bool _isInitialized;

        public static void Initialize()
        {
            if (_isInitialized)
                return;

            // Logger
            {
                // Private settings
                const string logDirectory = "";
                const string logFilePrefix = "";
                const ELogOutputFormat outputFormat = ELogOutputFormat.JsonLines;
                const bool writeToConsole = true;

                // Emergency Shutdown Code
                const int emergencyShutdownCode = 100;

                try
                {
                    InitializeLogger(
                        logDirectory: logDirectory,
                        logFilePrefix: logFilePrefix,
                        outputFormat: outputFormat,
                        writeToConsole: writeToConsole
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine("An error occurred during logger initialization. More details: " + ex.Message);
                    Emergency.Shutdown(emergencyShutdownCode);
                }
            }

            // Application Settings
            {
                // Private settings
                const string storageDirectory = "";
                const string fileName = "";

                // Emergency Shutdown Code
                const int emergencyShutdownCode = 101;

                try
                {
                    InitializeApplicationSettings(
                        storageDirectory: storageDirectory,
                        fileName: fileName
                    );
                }
                catch (Exception ex)
                {
                    Logger.Critical("An error occurred during AppSettings initialization.", ex);
                    Emergency.Shutdown(emergencyShutdownCode);
                }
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
    }
}
