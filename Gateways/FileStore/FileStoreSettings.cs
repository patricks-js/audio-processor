namespace AudioProcessor.Gateways.FileStore;

public class FileStoreSettings
{
    public const string SectionName = "S3";

    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty; // host:port
    public string BucketName { get; set; } = string.Empty;
}