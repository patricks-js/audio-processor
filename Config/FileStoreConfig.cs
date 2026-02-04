using AudioProcessor.Gateways.FileStore;
using Microsoft.Extensions.Options;
using Minio;

namespace AudioProcessor.Config;

public static class FileStoreConfig
{
    public static void SetupFileStore(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<FileStoreSettings>(options =>
        {
            builder.Configuration.GetSection(FileStoreSettings.SectionName).Bind(options);

            var accessKey = builder.Configuration["S3_ACCESS_KEY"];
            if (!string.IsNullOrEmpty(accessKey)) options.AccessKey = accessKey;

            var secretKey = builder.Configuration["S3_SECRET_KEY"];
            if (!string.IsNullOrEmpty(secretKey)) options.SecretKey = secretKey;

            var bucketName = builder.Configuration["S3_BUCKET_NAME"];
            if (!string.IsNullOrEmpty(bucketName)) options.BucketName = bucketName;
    
            var endpoint = builder.Configuration["S3_ENDPOINT"];
            if (!string.IsNullOrEmpty(endpoint)) options.Endpoint = endpoint;
        });

        builder.Services.AddSingleton<IMinioClient>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<FileStoreSettings>>().Value;
            if (string.IsNullOrWhiteSpace(settings.BucketName) ||
                string.IsNullOrWhiteSpace(settings.AccessKey) ||
                string.IsNullOrWhiteSpace(settings.SecretKey) ||
                string.IsNullOrWhiteSpace(settings.Endpoint))
            {
                throw new InvalidOperationException(
                    "Missing S3 configuration. Please ensure S3_BUCKET_NAME, S3_ACCESS_KEY, S3_SECRET_KEY, and S3_ENDPOINT are set in .env or appsettings.json.");
            }

            return new MinioClient()
                .WithEndpoint(settings.Endpoint)
                .WithCredentials(settings.AccessKey, settings.SecretKey)
                .WithSSL(false)
                .Build();
        });
        
        builder.Services.AddScoped<IFileStoreService, FileStoreService>();
        
        builder.Services.AddHealthChecks()
            .AddCheck<FileStoreHealthCheck>("s3");
    }
}
