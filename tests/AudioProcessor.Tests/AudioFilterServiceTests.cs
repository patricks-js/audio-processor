using System.Text;
using AudioProcessor.Gateways.AudioFilter;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AudioProcessor.Tests;

public class AudioFilterServiceTests
{
    [Fact]
    public async Task ApplyFilter_ShouldCreateM4aOutput()
    {
        var service = new AudioFilterService(NullLogger<AudioFilterService>.Instance);
        var inputPath = CreateTestWavFile();
        var outputPath = string.Empty;

        try
        {
            outputPath = await service.ApplyFilter(inputPath);

            Assert.True(File.Exists(outputPath));
            Assert.EndsWith(".m4a", outputPath);
            Assert.True(new FileInfo(outputPath).Length > 0);
        }
        finally
        {
            if (File.Exists(inputPath))
                File.Delete(inputPath);
            if (!string.IsNullOrWhiteSpace(outputPath) && File.Exists(outputPath))
                File.Delete(outputPath);
        }
    }

    private static string CreateTestWavFile()
    {
        const int sampleRate = 44100;
        const short bitsPerSample = 16;
        const short channels = 1;
        const int seconds = 1;

        var numSamples = sampleRate * seconds;
        var byteRate = sampleRate * channels * (bitsPerSample / 8);
        var blockAlign = (short)(channels * (bitsPerSample / 8));
        var subchunk2Size = numSamples * channels * (bitsPerSample / 8);
        var chunkSize = 36 + subchunk2Size;

        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.wav");

        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: false);

        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(chunkSize);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write(channels);
        writer.Write(sampleRate);
        writer.Write(byteRate);
        writer.Write(blockAlign);
        writer.Write(bitsPerSample);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(subchunk2Size);
        writer.Write(new byte[subchunk2Size]);

        return path;
    }
}
