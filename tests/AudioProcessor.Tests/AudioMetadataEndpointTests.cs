using System.Net;
using System.Net.Http.Json;
using AudioProcessor.Data;
using AudioProcessor.Data.Entities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AudioProcessor.Tests;

public class AudioMetadataEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AudioMetadataEndpointTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetFile_ReturnsMetadataWithSummary()
    {
        long id;
        var fileStoreUuid = Guid.NewGuid();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var audioFile = new AudioFile
            {
                FileStoreUuid = fileStoreUuid,
                Url = "http://localhost:9000/test/audio/test.m4a",
                PublicUrl = "http://localhost:9000/test/audio/test.m4a",
                Extension = ".m4a",
                OriginalFileName = "test.wav",
                Summary = "summary",
                CreatedAt = DateTime.UtcNow
            };

            db.AudioFiles.Add(audioFile);
            await db.SaveChangesAsync();
            id = audioFile.Id;
        }

        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"/audio/files/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<AudioMetadataResponse>();
        Assert.NotNull(payload);
        Assert.Equal(id, payload!.Id);
        Assert.Equal(fileStoreUuid, payload.FileStoreUuid);
        Assert.Equal("summary", payload.Summary);
        Assert.Equal(".m4a", payload.Extension);
        Assert.Equal("test.wav", payload.OriginalFileName);
    }

    [Fact]
    public async Task GetFile_ReturnsNotFound_WhenMissing()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"/audio/files/{long.MaxValue}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ListFiles_IncludesSummary()
    {
        var fileStoreUuid = Guid.NewGuid();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var audioFile = new AudioFile
            {
                FileStoreUuid = fileStoreUuid,
                Url = "http://localhost:9000/test/audio/test.m4a",
                PublicUrl = "http://localhost:9000/test/audio/test.m4a",
                Extension = ".m4a",
                OriginalFileName = "test.wav",
                Summary = "summary-list",
                CreatedAt = DateTime.UtcNow
            };

            db.AudioFiles.Add(audioFile);
            await db.SaveChangesAsync();
        }

        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/audio/files?limit=10&offset=0");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<AudioFilesResponse>();
        Assert.NotNull(payload);
        Assert.NotEmpty(payload!.Files);
        Assert.Contains(payload.Files, item => item.Summary == "summary-list");
    }

    private sealed class AudioMetadataResponse
    {
        public long Id { get; set; }
        public Guid FileStoreUuid { get; set; }
        public string Url { get; set; } = string.Empty;
        public string PublicUrl { get; set; } = string.Empty;
        public string Extension { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    private sealed class AudioFilesResponse
    {
        public int Total { get; set; }
        public int Limit { get; set; }
        public int Offset { get; set; }
        public List<AudioMetadataResponse> Files { get; set; } = new();
    }
}
