using System.Text;
using AudioProcessor.Gateways.AudioCompress;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AudioProcessor.Tests;

public class AudioCompressServiceTests
{
    [Fact]
    public async Task CompressFile_ShouldCreateM4aAndReduceSize()
    {
        var service = new AudioCompressService(NullLogger<AudioCompressService>.Instance);
        var inputPath = CreateTestWavFile();
        var outputPath = string.Empty;

        try
        {
            outputPath = await service.CompressFile(inputPath);

            Assert.True(File.Exists(outputPath));
            Assert.Equal(".m4a", Path.GetExtension(outputPath).ToLowerInvariant());

            var inputSize = new FileInfo(inputPath).Length;
            var outputSize = new FileInfo(outputPath).Length;

            Assert.True(outputSize > 0);
            Assert.True(outputSize < inputSize);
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
