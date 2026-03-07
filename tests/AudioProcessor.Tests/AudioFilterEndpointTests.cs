using System.Net;
using AudioProcessor.Data;
using AudioProcessor.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AudioProcessor.Tests;

public class AudioFilterEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AudioFilterEndpointTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task FilterFile_ReturnsOkAndCreatesNewRecord()
    {
        var fileUuid = Guid.NewGuid();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AudioFiles.Add(new AudioFile
            {
                FileStoreUuid = fileUuid,
                Url = "http://localhost:9000/test/audio/test.m4a",
                PublicUrl = "http://localhost:9000/test/audio/test.m4a",
                Extension = ".m4a",
                OriginalFileName = "test.wav",
                Summary = "test summary",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        long id;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            id = await db.AudioFiles
                .Where(f => f.FileStoreUuid == fileUuid)
                .Select(f => f.Id)
                .FirstAsync();
        }

        using var client = _factory.CreateClient();
        using var response = await client.PostAsync($"/audio/files/{id}/filter", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var filteredFile = await db.AudioFiles
                .Where(f => f.OriginalFileName == "filtered_test.wav")
                .FirstOrDefaultAsync();

            Assert.NotNull(filteredFile);
            Assert.Equal(".m4a", filteredFile.Extension);
            Assert.Equal("test summary", filteredFile.Summary);
        }
    }

    [Fact]
    public async Task FilterFile_ReturnsNotFoundForMissingFile()
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync("/audio/files/999999/filter", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
