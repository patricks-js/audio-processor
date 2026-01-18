using System.Diagnostics;
using AudioProcessor.UseCases;
using FFMpegCore;
using FFMpegCore.Enums;
using FFMpegCore.Pipes;

namespace AudioProcessor.Gateways.AudioCompress;

public class AudioCompressService
{
    public async Task<string> CompressFile(string inputPath)
    {
        var outputPath = Path.ChangeExtension(inputPath, ".m4a");

        var args =
            $"-y -i \"{inputPath}\" " +
            "-vn -map_metadata -1 " +
            "-c:a aac -q:a 2 " +
            $"\"{outputPath}\"";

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
}