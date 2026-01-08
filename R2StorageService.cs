using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.AspNetCore.Mvc;

namespace AudioProcessor;

public class R2StorageService(IAmazonS3 s3)
{
    public async Task UploadAsync(
        IFormFile file,
        string bucketName,
        string key)
    {
        await using var stream = file.OpenReadStream();

        var request = new PutObjectRequest()
        {
            BucketName = bucketName,
            Key = key,
            InputStream = stream,
            ContentType = file.ContentType,
            DisablePayloadSigning =  true,
            DisableDefaultChecksumValidation =  true,
        };

        await s3.PutObjectAsync(request);
    }

    public async Task<ListBucketsResponse> ListBuckets()
    {
        return await s3.ListBucketsAsync();
    }
}
