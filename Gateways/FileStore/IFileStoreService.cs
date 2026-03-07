using Minio.DataModel.Result;

namespace AudioProcessor.Gateways.FileStore;

public interface IFileStoreService
{
    Task UploadAsync(IFormFile file, string key);
    Task UploadAsync(Stream stream, string key, string contentType);
    Task<Stream> DownloadAsync(string key);
    Task<ListAllMyBucketsResult> ListBuckets();
    Task DeleteAsync(string key);
    string GetFileUrl(string key);
}
