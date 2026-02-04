using System.Net;
using AudioProcessor.Data;
using AudioProcessor.Data.Entities;
using AudioProcessor.Gateways.FileStore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AudioProcessor.Tests;

public class AudioDeleteEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AudioDeleteEndpointTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DeleteFile_RemovesBucketObjectAndDbRecord()
    {
        var fileStore = (FakeFileStoreService)_factory.Services.GetRequiredService<IFileStoreService>();
        var fileUuid = Guid.NewGuid();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var audioFile = new AudioFile
            {
                FileStoreUuid = fileUuid,
                Url = "http://localhost:9000/test/audio/test.m4a",
                PublicUrl = "http://localhost:9000/test/audio/test.m4a",
                Extension = ".m4a",
                OriginalFileName = "test.wav",
                Summary = "summary",
                CreatedAt = DateTime.UtcNow
            };

            db.AudioFiles.Add(audioFile);
            await db.SaveChangesAsync();
        }

        long id;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            id = await db.AudioFiles.Select(file => file.Id).FirstAsync();
        }

        using var client = _factory.CreateClient();
        using var response = await client.DeleteAsync($"/audio/files/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var deleted = await db.AudioFiles.FindAsync(id);
            Assert.Null(deleted);
        }

        var expectedKey = $"audio/{fileUuid}.m4a";
        Assert.Contains(expectedKey, fileStore.DeletedKeys);
    }
}
