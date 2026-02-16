using AudioProcessor.UseCases;
using Xunit;

namespace AudioProcessor.Tests;

public class BackgroundJobQueueTests
{
    [Fact]
    public async Task QueueBackgroundWorkItemAsync_ShouldAddItemToQueue()
    {
        // Arrange
        var queue = new BackgroundJobQueue();
        var job = new AudioProcessingJob(Guid.NewGuid(), "test.mp3", "original.mp3");

        // Act
        await queue.QueueBackgroundWorkItemAsync(job);

        // Assert
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var result = new List<AudioProcessingJob>();

        try
        {
            await foreach (var item in queue.DequeueAllAsync(cts.Token))
            {
                result.Add(item);
                if (result.Count >= 1) break;
            }
        }
        catch (OperationCanceledException) { }
        
        Assert.Single(result);
        Assert.Equal(job, result[0]);
    }
}
