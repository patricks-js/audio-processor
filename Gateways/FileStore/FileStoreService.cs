using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Minio.DataModel.Result;

namespace AudioProcessor.Gateways.FileStore;

public class FileStoreService(IMinioClient fileStore, IOptions<FileStoreSettings> settings) : IFileStoreService
{
    private readonly FileStoreSettings _settings = settings.Value;
    
    public async Task UploadAsync(
        IFormFile file,
        string key)
    {
        await using var stream = file.OpenReadStream();

        var putObjectArgs = new PutObjectArgs()
            .WithBucket(_settings.BucketName)
            .WithObject(key)
            .WithStreamData(stream)
            .WithObjectSize(stream.Length)
            .WithContentType(file.ContentType);
        
        await fileStore.PutObjectAsync(putObjectArgs).ConfigureAwait(false);
    }
    
    public async Task UploadAsync(Stream stream, string key, string contentType)
    {
        var putObjectArgs = new PutObjectArgs()
            .WithBucket(_settings.BucketName)
            .WithObject(key)
            .WithStreamData(stream)
            .WithObjectSize(stream.Length)
            .WithContentType(contentType);

        await fileStore.PutObjectAsync(putObjectArgs).ConfigureAwait(false);
    }

    public async Task<Stream> DownloadAsync(string key)
    {
        var memoryStream = new MemoryStream();

        var getObjectArgs = new GetObjectArgs()
            .WithBucket(_settings.BucketName)
            .WithObject(key)
            .WithCallbackStream(async (stream, ct) =>
            {
                await stream.CopyToAsync(memoryStream, ct);
            });

        await fileStore.GetObjectAsync(getObjectArgs).ConfigureAwait(false);
        memoryStream.Position = 0;
        return memoryStream;
    }

    public async Task<ListAllMyBucketsResult> ListBuckets()
    {
        return await fileStore.ListBucketsAsync().ConfigureAwait(false);
    }

    public async Task DeleteAsync(string key)
    {
        var removeArgs = new RemoveObjectArgs()
            .WithBucket(_settings.BucketName)
            .WithObject(key);

        await fileStore.RemoveObjectAsync(removeArgs).ConfigureAwait(false);
    }

    public string GetFileUrl(string key)
    {
        var endpoint = _settings.Endpoint;
        if (!endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !endpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            endpoint = $"http://{endpoint}";
        }

        return $"{endpoint}/{_settings.BucketName}/{key}";
    }
}
