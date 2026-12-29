using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Alyona.Lib.Logger
{
    public class AppLogger
    {
        private readonly object _syncRoot = new();
        private readonly string? _logDirectory;
        private readonly string _logFilePrefix;
        private readonly ELogOutputFormat _outputFormat;
        private readonly bool _writeToConsole;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public bool IsDebug { get; set; }

        public ELogLevel MinimumLevel { get; set; }

        public AppLogger(string? logDirectory = null, string logFilePrefix = "app", bool isDebug = false, ELogOutputFormat outputFormat = ELogOutputFormat.Text, bool writeToConsole = true, ELogLevel minimumLevel = ELogLevel.Info)
        {
            _logDirectory = logDirectory;
            _logFilePrefix = string.IsNullOrWhiteSpace(logFilePrefix) ? "app" : logFilePrefix;
            IsDebug = isDebug;
            _outputFormat = outputFormat;
            _writeToConsole = writeToConsole;
            MinimumLevel = minimumLevel;

            if (!string.IsNullOrWhiteSpace(_logDirectory))
                Directory.CreateDirectory(_logDirectory);
        }

        public void Trace(string message, string? appName = null, string? appId = null, [CallerMemberName] string callerMethod = "", [CallerFilePath] string callerFile = "", [CallerLineNumber] int callerLine = 0)
            => Log(ELogLevel.Trace, message, appName, appId, null, callerMethod, callerFile, callerLine);

        public void Debug(string message, string? appName = null, string? appId = null, [CallerMemberName] string callerMethod = "", [CallerFilePath] string callerFile = "", [CallerLineNumber] int callerLine = 0)
            => Log(ELogLevel.Debug, message, appName, appId, null, callerMethod, callerFile, callerLine);

        public void Info(string message, string? appName = null, string? appId = null, [CallerMemberName] string callerMethod = "", [CallerFilePath] string callerFile = "", [CallerLineNumber] int callerLine = 0)
            => Log(ELogLevel.Info, message, appName, appId, null, callerMethod, callerFile, callerLine);

        public void Warning(string message, string? appName = null, string? appId = null, [CallerMemberName] string callerMethod = "", [CallerFilePath] string callerFile = "", [CallerLineNumber] int callerLine = 0)
            => Log(ELogLevel.Warning, message, appName, appId, null, callerMethod, callerFile, callerLine);

        public void Error(string message, Exception? ex = null, string? appName = null, string? appId = null, [CallerMemberName] string callerMethod = "", [CallerFilePath] string callerFile = "", [CallerLineNumber] int callerLine = 0)
            => Log(ELogLevel.Error, message, appName, appId, ex, callerMethod, callerFile, callerLine);

        public void Critical(string message, Exception? ex = null, string? appName = null, string? appId = null, [CallerMemberName] string callerMethod = "", [CallerFilePath] string callerFile = "", [CallerLineNumber] int callerLine = 0)
            => Log(ELogLevel.Critical, message, appName, appId, ex, callerMethod, callerFile, callerLine);

        public void Log(ELogLevel level, string message, string? appName = null, string? appId = null, Exception? exception = null, [CallerMemberName] string callerMethod = "", [CallerFilePath] string callerFile = "", [CallerLineNumber] int callerLine = 0)
        {
            if (level < MinimumLevel)
                return;

            DateTime now = DateTime.Now;
            string levelTag = level switch
            {
                ELogLevel.Trace => "TRC",
                ELogLevel.Debug => "DBG",
                ELogLevel.Info => "INF",
                ELogLevel.Warning => "WRN",
                ELogLevel.Error => "ERR",
                ELogLevel.Critical => "CRT",
                _ => level.ToString().ToUpperInvariant()
            };

            string? shortFileName = IsDebug && !string.IsNullOrEmpty(callerFile)
                ? Path.GetFileName(callerFile)
                : null;

            string formattedLineAsText = FormatAsText(now, levelTag, message, appName, appId, exception, callerMethod, shortFileName, callerLine);

            string formattedLine = _outputFormat == ELogOutputFormat.JsonLines
                ? FormatAsJson(now, levelTag, message, appName, appId, exception, callerMethod, shortFileName, callerLine)
                : formattedLineAsText;

            lock (_syncRoot)
            {
                if (_writeToConsole)
                    WriteToConsoleColored(level, formattedLineAsText);

                if (!string.IsNullOrWhiteSpace(_logDirectory))
                {
                    string ext = _outputFormat == ELogOutputFormat.JsonLines ? "jsonl" : "log";
                    string filePath = Path.Combine(_logDirectory, $"{_logFilePrefix}_{now:yyyy-MM-dd}.{ext}");
                    File.AppendAllText(filePath, formattedLine + Environment.NewLine, Encoding.UTF8);
                }
            }
        }

        private string FormatAsText(DateTime timestamp, string levelTag, string message, string? appName, string? appId, Exception? exception, string callerMethod, string? callerFile, int callerLine)
        {
            var sb = new StringBuilder();

            sb.Append($"[{timestamp:dd.MM.yyyy HH:mm:ss}] [{levelTag}]");

            if (IsDebug && !string.IsNullOrEmpty(callerMethod))
            {
                if (!string.IsNullOrEmpty(callerFile))
                    sb.Append($" [{callerFile}:{callerLine} {callerMethod}]");
                else
                    sb.Append($" [{callerMethod}]");
            }

            if (!string.IsNullOrWhiteSpace(appName) || !string.IsNullOrWhiteSpace(appId))
            {
                sb.Append(' ');
                if (!string.IsNullOrWhiteSpace(appId))
                    sb.Append($"({appId}) ");
                if (!string.IsNullOrWhiteSpace(appName))
                    sb.Append($"{appName}: ");
            }
            else
                sb.Append(' ');

            string normalizedMessage = message.Replace("\r\n", "\n");
            if (normalizedMessage.Contains('\n'))
            {
                string[] lines = normalizedMessage.Split('\n');
                sb.Append(lines[0]);
                for (int i = 1; i < lines.Length; i++)
                {
                    sb.AppendLine();
                    sb.Append("    | ").Append(lines[i]);
                }
            }
            else
                sb.Append(normalizedMessage);

            if (exception is not null)
            {
                sb.AppendLine();
                sb.Append($"    | Exception: {exception.GetType().Name}: {exception.Message}");
                if (!string.IsNullOrWhiteSpace(exception.StackTrace))
                {
                    foreach (string traceLine in exception.StackTrace.Replace("\r\n", "\n").Split('\n'))
                    {
                        sb.AppendLine();
                        sb.Append("    | ").Append(traceLine.TrimStart());
                    }
                }
            }

            return sb.ToString();
        }

        private string FormatAsJson(DateTime timestamp, string levelTag, string message, string? appName, string? appId, Exception? exception, string callerMethod, string? callerFile, int callerLine)
        {
            var entry = new LogEntryModel
            {
                Timestamp = timestamp,
                Level = levelTag,
                ApplicationId = appId,
                ApplicationName = appName,
                CallerMethod = IsDebug ? callerMethod : null,
                CallerFile = IsDebug ? callerFile : null,
                CallerLine = IsDebug && callerLine > 0 ? callerLine : null,
                Message = message,
                Exception = exception?.ToString()
            };

            return JsonSerializer.Serialize(entry, JsonOptions);
        }

        private static void WriteToConsoleColored(ELogLevel level, string line)
        {
            ConsoleColor originalColor = Console.ForegroundColor;
            Console.ForegroundColor = level switch
            {
                ELogLevel.Trace => ConsoleColor.DarkGray,
                ELogLevel.Debug => ConsoleColor.Gray,
                ELogLevel.Info => ConsoleColor.White,
                ELogLevel.Warning => ConsoleColor.Yellow,
                ELogLevel.Error => ConsoleColor.Red,
                ELogLevel.Critical => ConsoleColor.DarkRed,
                _ => originalColor
            };

            Console.WriteLine(line);
            Console.ForegroundColor = originalColor;
        }
    }
}