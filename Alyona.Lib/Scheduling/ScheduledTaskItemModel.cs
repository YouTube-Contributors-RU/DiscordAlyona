namespace Alyona.Lib.Scheduling
{
    public sealed class ScheduledTaskItemModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public required string TaskType { get; set; }

        public required DateTimeOffset ExecuteAtUtc { get; set; }

        public string? Payload { get; set; }
    }
}