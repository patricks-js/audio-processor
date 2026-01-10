using Amazon.S3;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AudioProcessor;

public class R2HealthCheck(IAmazonS3 s3) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await s3.ListBucketsAsync(cancellationToken);

            return HealthCheckResult.Healthy("R2 is reachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "R2 is not reachable",
                ex
            );
        }
    }
}