using BenchmarkDotNet.Attributes;
using AudioProcessor.UseCases;

namespace AudioProcessor.Benchmarks;

/// <summary>
/// Benchmarks for BackgroundJobQueue.
/// Measures the throughput of the bounded Channel used for
/// queuing and dequeuing audio processing jobs.
/// </summary>
[MemoryDiagnoser]
[SimpleJob]
public class BackgroundJobQueueBenchmark
{
    private BackgroundJobQueue _queue = null!;

    /// <summary>
    /// Number of jobs to enqueue/dequeue per benchmark iteration.
    /// </summary>
    [Params(10, 100)]
    public int JobCount { get; set; }

    [IterationSetup]
    public void IterationSetup()
    {
        // Create a fresh queue for each iteration to avoid capacity issues
        _queue = new BackgroundJobQueue();
    }

    [Benchmark(Description = "Enqueue N jobs into the bounded channel")]
    public async Task EnqueueJobs()
    {
        for (var i = 0; i < JobCount; i++)
        {
            var job = new AudioProcessingJob(
                JobId: Guid.NewGuid(),
                FilePath: $"/tmp/audio_{i}.wav",
                OriginalFileName: $"audio_{i}.wav"
            );

            await _queue.QueueBackgroundWorkItemAsync(job);
        }
    }

    [Benchmark(Description = "Enqueue then dequeue N jobs")]
    public async Task EnqueueAndDequeueJobs()
    {
        // Enqueue all jobs first
        for (var i = 0; i < JobCount; i++)
        {
            await _queue.QueueBackgroundWorkItemAsync(new AudioProcessingJob(
                JobId: Guid.NewGuid(),
                FilePath: $"/tmp/audio_{i}.wav",
                OriginalFileName: $"audio_{i}.wav"
            ));
        }

        // Dequeue all jobs using a cancellation token that fires after draining
        using var cts = new CancellationTokenSource();
        var dequeued = 0;

        await foreach (var _ in _queue.DequeueAllAsync(cts.Token))
        {
            dequeued++;
            if (dequeued >= JobCount)
            {
                cts.Cancel();
                break;
            }
        }
    }
}
