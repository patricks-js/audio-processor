using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace AudioProcessor.Gateways.AudioCompress;

public class AudioCompressService(ILogger<AudioCompressService> logger)
{
    public async Task<string> CompressFile(string inputPath)
    {
        var outputPath = Path.ChangeExtension(inputPath, ".m4a");
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation("Starting audio compression from {InputPath} to {OutputPath}", inputPath, outputPath);

        var args =
            $"-y -i \"{inputPath}\" " +
            "-vn -map_metadata -1 " +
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
            logger.LogInformation("Audio compression finished in {ElapsedMs} ms", stopwatch.ElapsedMilliseconds);
        }
    }
}
