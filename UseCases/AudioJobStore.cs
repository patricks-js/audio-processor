using System.Collections.Concurrent;
using System.Threading.Channels;

namespace AudioProcessor.UseCases;

public enum AudioJobStatus
{
    Queued,
    Processing,
    Saving,
    Completed,
    Failed
}

public record ProcessingEvent(string Stage, string Message, object? Data = null)
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

public sealed class AudioJobState(Guid id)
{
    public Guid Id { get; } = id;
    public AudioJobStatus Status { get; set; } = AudioJobStatus.Queued;
    public UploadAudioResult? Result { get; set; }
    public string? Error { get; set; }
    public DateTimeOffset CreatedAt { get; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
    public Channel<ProcessingEvent> EventChannel { get; } =
        System.Threading.Channels.Channel.CreateUnbounded<ProcessingEvent>();
    public List<ProcessingEvent> Events { get; } = new();
    public object SyncRoot { get; } = new();
}

public sealed class AudioJobStore
{
    private readonly ConcurrentDictionary<Guid, AudioJobState> _jobs = new();

    public AudioJobState CreateJob()
    {
        var job = new AudioJobState(Guid.NewGuid());
        _jobs.TryAdd(job.Id, job);
        return job;
    }

    public bool TryGetJob(Guid id, out AudioJobState job)
    {
        return _jobs.TryGetValue(id, out job!);
    }

    public IReadOnlyList<ProcessingEvent> GetEventsSnapshot(AudioJobState job)
    {
        lock (job.SyncRoot)
        {
            return job.Events.ToList();
        }
    }

    public AudioJobStatus GetStatus(AudioJobState job)
    {
        lock (job.SyncRoot)
        {
            return job.Status;
        }
    }

    public void AppendEvent(Guid id, ProcessingEvent processingEvent)
    {
        if (!_jobs.TryGetValue(id, out var job))
            return;

        lock (job.SyncRoot)
        {
            job.Events.Add(processingEvent);
        }

        job.EventChannel.Writer.TryWrite(processingEvent);
    }

    public void SetStatus(Guid id, AudioJobStatus status, UploadAudioResult? result = null, string? error = null)
    {
        if (!_jobs.TryGetValue(id, out var job))
            return;

        lock (job.SyncRoot)
        {
            job.Status = status;
            if (result is not null)
                job.Result = result;
            if (!string.IsNullOrWhiteSpace(error))
                job.Error = error;

            if (status is AudioJobStatus.Completed or AudioJobStatus.Failed)
                job.CompletedAt = DateTimeOffset.UtcNow;
        }

        if (status is AudioJobStatus.Completed or AudioJobStatus.Failed)
            job.EventChannel.Writer.TryComplete();
    }
}
