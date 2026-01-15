using Amazon.S3;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AudioProcessor.Gateways.FileStore;

public class FileStoreHealthCheck(IAmazonS3 s3) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await s3.ListBucketsAsync(cancellationToken);

            return HealthCheckResult.Healthy("File Store is reachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "File Store is not reachable",
                ex
            );
        }
    }
}