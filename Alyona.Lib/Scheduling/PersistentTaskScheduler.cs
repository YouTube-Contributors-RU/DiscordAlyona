using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace Alyona.Lib.Scheduling
{
    public sealed class PersistentTaskScheduler : IDisposable
    {
        private readonly string _filePath;
        private readonly TimeSpan _pollInterval;
        private readonly object _fileLock = new();

        private readonly Dictionary<string, ScheduledTaskItemModel> _tasks = new();
        private readonly ConcurrentDictionary<string, Func<ScheduledTaskItemModel, CancellationToken, Task>> _handlers =
            new(StringComparer.OrdinalIgnoreCase);

        private CancellationTokenSource? _cts;
        private Task? _workerTask;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public event Action<string, Exception?>? OnError;

        public PersistentTaskScheduler(string storageDirectory, string fileName = "scheduled_tasks.json", TimeSpan? pollInterval = null)
        {
            if (string.IsNullOrWhiteSpace(storageDirectory))
                throw new ArgumentException("The directory path cannot be empty.", nameof(storageDirectory));

            Directory.CreateDirectory(storageDirectory);
            _filePath = Path.Combine(storageDirectory, fileName);
            _pollInterval = pollInterval ?? TimeSpan.FromSeconds(1);

            LoadFromDisk();
        }

        public void RegisterHandler(string taskType, Func<ScheduledTaskItemModel, CancellationToken, Task> handler)
        {
            if (string.IsNullOrWhiteSpace(taskType))
                throw new ArgumentException("The task type cannot be empty.", nameof(taskType));

            ArgumentNullException.ThrowIfNull(handler);
            _handlers[taskType] = handler;
        }

        public void Start()
        {
            if (_workerTask is not null && !_workerTask.IsCompleted)
                return;

            _cts = new CancellationTokenSource();
            _workerTask = Task.Run(() => RunLoopAsync(_cts.Token));
        }

        public async Task StopAsync()
        {
            if (_cts is null || _workerTask is null)
                return;

            _cts.Cancel();
            try
            {
                await _workerTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                _workerTask = null;
            }
        }

        public ScheduledTaskItemModel Schedule(string taskType, TimeSpan delay, string? payload = null, string? customId = null)
        {
            return ScheduleAt(taskType, DateTimeOffset.UtcNow.Add(delay), payload, customId);
        }

        public ScheduledTaskItemModel ScheduleAt(string taskType, DateTimeOffset executeAtUtc, string? payload = null, string? customId = null)
        {
            if (string.IsNullOrWhiteSpace(taskType))
                throw new ArgumentException("The task type cannot be empty.", nameof(taskType));

            var item = new ScheduledTaskItemModel
            {
                Id = string.IsNullOrWhiteSpace(customId) ? Guid.NewGuid().ToString("N") : customId,
                TaskType = taskType,
                ExecuteAtUtc = executeAtUtc.ToUniversalTime(),
                Payload = payload
            };

            lock (_fileLock)
            {
                _tasks[item.Id] = item;
                SaveToDiskLocked();
            }

            return item;
        }

        public bool Cancel(string taskId)
        {
            if (string.IsNullOrWhiteSpace(taskId))
                return false;

            lock (_fileLock)
            {
                if (!_tasks.Remove(taskId))
                    return false;

                SaveToDiskLocked();
                return true;
            }
        }

        public IReadOnlyList<ScheduledTaskItemModel> GetPendingTasks()
        {
            lock (_fileLock)
            {
                return _tasks.Values.OrderBy(t => t.ExecuteAtUtc).ToList();
            }
        }

        private async Task RunLoopAsync(CancellationToken cancellationToken)
        {
            await ProcessDueTasksAsync(cancellationToken).ConfigureAwait(false);

            using var timer = new PeriodicTimer(_pollInterval);
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                await ProcessDueTasksAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        private async Task ProcessDueTasksAsync(CancellationToken cancellationToken)
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            List<ScheduledTaskItemModel> dueTasks;

            lock (_fileLock)
            {
                dueTasks = _tasks.Values
                    .Where(t => t.ExecuteAtUtc <= now)
                    .OrderBy(t => t.ExecuteAtUtc)
                    .ToList();

                if (dueTasks.Count == 0)
                    return;

                foreach (var task in dueTasks)
                {
                    _tasks.Remove(task.Id);
                }

                SaveToDiskLocked();
            }

            foreach (var task in dueTasks)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    RequeueTask(task);
                    break;
                }

                if (!_handlers.TryGetValue(task.TaskType, out var handler))
                {
                    OnError?.Invoke($"No handler found for task type '{task.TaskType}' (ID: {task.Id}).", null);
                    continue;
                }

                try
                {
                    await handler(task, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    OnError?.Invoke($"Error executing task '{task.TaskType}' (ID: {task.Id}).", ex);
                }
            }
        }

        private void RequeueTask(ScheduledTaskItemModel task)
        {
            lock (_fileLock)
            {
                _tasks[task.Id] = task;
                SaveToDiskLocked();
            }
        }

        private void LoadFromDisk()
        {
            lock (_fileLock)
            {
                _tasks.Clear();
                if (!File.Exists(_filePath))
                    return;

                try
                {
                    string json = File.ReadAllText(_filePath, Encoding.UTF8);
                    var items = JsonSerializer.Deserialize<List<ScheduledTaskItemModel>>(json, JsonOptions);
                    if (items is null)
                        return;

                    foreach (var item in items)
                    {
                        _tasks[item.Id] = item;
                    }
                }
                catch (Exception ex)
                {
                    OnError?.Invoke("Failed to load the list of scheduled tasks.", ex);
                }
            }
        }

        private void SaveToDiskLocked()
        {
            string tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
            string json = JsonSerializer.Serialize(_tasks.Values.ToList(), JsonOptions);

            try
            {
                File.WriteAllText(tempPath, json, Encoding.UTF8);
                File.Move(tempPath, _filePath, overwrite: true);
            }
            catch
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
                throw;
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
    }
}