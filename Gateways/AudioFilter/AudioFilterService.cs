using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace AudioProcessor.Gateways.AudioFilter;

public class AudioFilterService(ILogger<AudioFilterService> logger)
{
    public async Task<string> ApplyFilter(string inputPath)
    {
        var outputPath = Path.ChangeExtension(inputPath, ".filtered.m4a");
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation("Starting audio filter from {InputPath} to {OutputPath}", inputPath, outputPath);

        var args =
            $"-y -i \"{inputPath}\" " +
            "-af \"afftdn,atempo=1.25,volume=1.2\" " +
            "-c:a aac -q:a 2 " +
            $"\"{outputPath}\"";

        try
        {
            var process = Process.Start(new ProcessStartInfo()
            {
                FileName = "ffmpeg",
                Arguments = args,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }) ?? throw new InvalidOperationException("Failed to start ffmpeg");

            var stderr = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            return process.ExitCode != 0 ? throw new InvalidOperationException(stderr) : outputPath;
        }
        finally
        {
            stopwatch.Stop();
            logger.LogInformation("Audio filter finished in {ElapsedMs} ms", stopwatch.ElapsedMilliseconds);
        }
    }
}
