using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

namespace AudioProcessor;

public class R2StorageService(IAmazonS3 s3, IOptions<R2Settings> settings)
{
    private readonly R2Settings _settings = settings.Value;

    public async Task UploadAsync(
        IFormFile file,
        string key)
    {
        await using var stream = file.OpenReadStream();

        var request = new PutObjectRequest()
        {
            BucketName = _settings.BucketName,
            Key = key,
            InputStream = stream,
            ContentType = file.ContentType,
            DisablePayloadSigning = true,
            DisableDefaultChecksumValidation = true,
        };

        await s3.PutObjectAsync(request);
    }

    public async Task<ListBucketsResponse> ListBuckets()
    {
        return await s3.ListBucketsAsync();
    }

    public string GetFileUrl(string key)
    {
        if (!string.IsNullOrEmpty(_settings.PublicUrl))
        {
            return $"{_settings.PublicUrl}/{key}";
        }
        
        // Default R2 URL structure (though often used with custom domains for public access)
        // https://<accountid>.r2.cloudflarestorage.com/<bucket>/<key> requires auth usually.
        // Assuming public access is enabled or this is the intended internal URL.
        // User asked: "https://{accountId}.r2.cloudflarestorage.com/{bucket}/{objectKey}"
        return $"https://{_settings.AccountId}.r2.cloudflarestorage.com/{_settings.BucketName}/{key}";
    }
}
