using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Http;
using AudioProcessor.UseCases;

namespace AudioProcessor.Benchmarks;

/// <summary>
/// Benchmarks for ValidateAudioFile.
/// Measures the overhead of file validation logic across
/// valid files, oversized files, and invalid extensions.
/// </summary>
[MemoryDiagnoser]
[SimpleJob]
public class ValidateAudioFileBenchmark
{
    private IFormFile _validMp3File = null!;
    private IFormFile _validWavFile = null!;
    private IFormFile _oversizedFile = null!;
    private IFormFile _invalidExtensionFile = null!;

    [GlobalSetup]
    public void Setup()
    {
        _validMp3File = CreateFormFile("audio.mp3", sizeBytes: 1024 * 512); // 512 KB
        _validWavFile = CreateFormFile("recording.wav", sizeBytes: 1024 * 1024); // 1 MB
        _oversizedFile = CreateFormFile("large.mp3", sizeBytes: 1024 * 1024 * 11); // 11 MB — over limit
        _invalidExtensionFile = CreateFormFile("video.ogg", sizeBytes: 1024 * 512);
    }

    [Benchmark(Description = "Validate valid MP3 file")]
    public bool ValidValidMp3()
    {
        try
        {
            return ValidateAudioFile.IsAudioFileValid(_validMp3File);
        }
        catch
        {
            return false;
        }
    }

    [Benchmark(Description = "Validate valid WAV file")]
    public bool ValidValidWav()
    {
        try
        {
            return ValidateAudioFile.IsAudioFileValid(_validWavFile);
        }
        catch
        {
            return false;
        }
    }

    [Benchmark(Description = "Validate oversized file (should throw)")]
    public bool ValidOversizedFile()
    {
        try
        {
            return ValidateAudioFile.IsAudioFileValid(_oversizedFile);
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    [Benchmark(Description = "Validate unsupported extension (should throw)")]
    public bool ValidInvalidExtension()
    {
        try
        {
            return ValidateAudioFile.IsAudioFileValid(_invalidExtensionFile);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    [Benchmark(Description = "Get file extension only")]
    public string GetExtension()
    {
        return ValidateAudioFile.GetFileExtension(_validMp3File);
    }

    private static IFormFile CreateFormFile(string fileName, long sizeBytes)
    {
        var content = new byte[sizeBytes];
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, sizeBytes, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "audio/mpeg"
        };
    }
}
