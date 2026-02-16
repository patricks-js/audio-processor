using System.Threading.Channels;

namespace AudioProcessor.UseCases;

public record AudioProcessingJob(Guid JobId, string FilePath, string OriginalFileName);

public interface IBackgroundJobQueue
{
    ValueTask QueueBackgroundWorkItemAsync(AudioProcessingJob workItem);
    IAsyncEnumerable<AudioProcessingJob> DequeueAllAsync(CancellationToken cancellationToken);
}

public class BackgroundJobQueue : IBackgroundJobQueue
{
    private readonly Channel<AudioProcessingJob> _queue;

    public BackgroundJobQueue()
    {
        // Bounded channel to prevent memory exhaustion if too many requests come in.
        var options = new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.Wait
        };
        _queue = Channel.CreateBounded<AudioProcessingJob>(options);
    }

    public async ValueTask QueueBackgroundWorkItemAsync(AudioProcessingJob workItem)
    {
        await _queue.Writer.WriteAsync(workItem);
    }

    public IAsyncEnumerable<AudioProcessingJob> DequeueAllAsync(CancellationToken cancellationToken)
    {
        return _queue.Reader.ReadAllAsync(cancellationToken);
    }
}
