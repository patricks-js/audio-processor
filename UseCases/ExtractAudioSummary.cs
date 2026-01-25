using System.Diagnostics;
using AudioProcessor.Gateways.AssemblyAi;
using Microsoft.Extensions.Logging;

namespace AudioProcessor.UseCases;

public class ExtractAudioSummary(AssemblyAiClient assemblyAiClient, ILogger<ExtractAudioSummary> logger)
{
    private const int SummaryMaxLength = 50;

    public async Task<string> Execute(string filePath, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var summary = await assemblyAiClient.GenerateSummaryAsync(filePath, cancellationToken);
            return SummaryTrimmer.TrimToMax(summary, SummaryMaxLength);
        }
        finally
        {
            stopwatch.Stop();
            logger.LogInformation("Audio summary extracted in {ElapsedMs} ms", stopwatch.ElapsedMilliseconds);
        }
    }
}
