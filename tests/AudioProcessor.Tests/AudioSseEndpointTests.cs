using System.Net;
using System.Text;
using AudioProcessor.UseCases;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AudioProcessor.Tests;

public class AudioSseEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AudioSseEndpointTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EventsEndpoint_StreamsEvents()
    {
        var jobStore = _factory.Services.GetRequiredService<AudioJobStore>();
        var job = jobStore.CreateJob();

        using var client = _factory.CreateClient();
        using var response = await client.GetAsync(
            $"/audio/upload/{job.Id}/events",
            HttpCompletionOption.ResponseHeadersRead);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var appendTask = Task.Run(async () =>
        {
            jobStore.AppendEvent(job.Id, new ProcessingEvent("queued", "Job queued."));
            await Task.Delay(50);
            jobStore.AppendEvent(job.Id, new ProcessingEvent("processing_started", "Processing started."));
            await Task.Delay(50);
            jobStore.AppendEvent(job.Id, new ProcessingEvent("completed", "Processing completed."));
            jobStore.SetStatus(job.Id, AudioJobStatus.Completed);
        });

        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream, Encoding.UTF8);

        var events = new List<string>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        while (!cts.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync().WaitAsync(cts.Token);
            if (line is null)
                break;

            if (line.StartsWith("event: ", StringComparison.Ordinal))
            {
                var stage = line["event: ".Length..].Trim();
                events.Add(stage);

                if (stage == "completed")
                    break;
            }
        }

        await appendTask;

        Assert.Contains("queued", events);
        Assert.Contains("processing_started", events);
        Assert.Contains("completed", events);
    }

    [Fact]
    public async Task EventsEndpoint_ReturnsNotFound_WhenJobMissing()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync(
            $"/audio/upload/{Guid.NewGuid()}/events",
            HttpCompletionOption.ResponseHeadersRead);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
