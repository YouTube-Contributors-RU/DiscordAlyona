namespace Alyona.Lib.Logger
{
    public sealed class LogEntryModel
    {
        public required DateTime Timestamp { get; init; }
        public required string Level { get; init; }
        public string? ApplicationId { get; init; }
        public string? ApplicationName { get; init; }
        public string? CallerMethod { get; init; }
        public string? CallerFile { get; init; }
        public int? CallerLine { get; init; }
        public required string Message { get; init; }
        public string? Exception { get; init; }
    }
}
