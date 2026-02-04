using System.Collections.Concurrent;
using AudioProcessor.Gateways.FileStore;
using Microsoft.AspNetCore.Http;
using Minio.DataModel.Result;

namespace AudioProcessor.Tests;

public sealed class FakeFileStoreService : IFileStoreService
{
    public ConcurrentBag<string> DeletedKeys { get; } = new();

    public Task UploadAsync(IFormFile file, string key)
    {
        return Task.CompletedTask;
    }

    public Task<ListAllMyBucketsResult> ListBuckets()
    {
        throw new NotImplementedException("Buckets not required in tests.");
    }

    public Task DeleteAsync(string key)
    {
        DeletedKeys.Add(key);
        return Task.CompletedTask;
    }

    public string GetFileUrl(string key)
    {
        return $"http://localhost:9000/test/{key}";
    }
}
