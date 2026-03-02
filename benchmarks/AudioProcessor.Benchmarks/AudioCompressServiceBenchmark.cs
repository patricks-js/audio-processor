using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Logging.Abstractions;
using AudioProcessor.Gateways.AudioCompress;
using System.Diagnostics;

namespace AudioProcessor.Benchmarks;

/// <summary>
/// Benchmarks for AudioCompressService.CompressFile.
/// Tests compression of WAV audio files with different durations
/// to measure FFmpeg encoding throughput and latency.
/// </summary>
[MemoryDiagnoser]
[SimpleJob]
public class AudioCompressServiceBenchmark
{
    private AudioCompressService _service = null!;
    private readonly Dictionary<int, string> _testFiles = new();

    /// <summary>
    /// Audio duration in seconds used as a benchmark parameter.
    /// BenchmarkDotNet will run each benchmark method for every value.
    /// </summary>
    [Params(1, 5, 10)]
    public int DurationSeconds { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _service = new AudioCompressService(NullLogger<AudioCompressService>.Instance);

        foreach (var duration in new[] { 1, 5, 10 })
        {
            var filePath = Path.Combine(Path.GetTempPath(), $"benchmark_audio_{duration}s.wav");
            GenerateSilentWav(filePath, duration);
            _testFiles[duration] = filePath;
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var filePath in _testFiles.Values)
        {
            if (File.Exists(filePath))
                File.Delete(filePath);

            var m4aPath = Path.ChangeExtension(filePath, ".m4a");
            if (File.Exists(m4aPath))
                File.Delete(m4aPath);
        }
    }

    [Benchmark(Description = "Compress WAV to M4A/AAC via FFmpeg")]
    public async Task CompressFile()
    {
        var inputPath = _testFiles[DurationSeconds];
        var outputPath = await _service.CompressFile(inputPath);

        // Delete output so the next iteration starts fresh
        if (File.Exists(outputPath))
            File.Delete(outputPath);
    }

    private static void GenerateSilentWav(string outputPath, int durationSeconds)
    {
        var args = $"-y -f lavfi -i anullsrc=r=44100:cl=stereo -t {durationSeconds} \"{outputPath}\"";

        var process = Process.Start(new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = args,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        }) ?? throw new InvalidOperationException("Failed to start ffmpeg during benchmark setup");

        process.WaitForExit();

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"FFmpeg failed to generate {durationSeconds}s WAV file");
    }
}
