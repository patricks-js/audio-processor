using System.Collections.Concurrent;
using System.Text;
using AudioProcessor.Gateways.FileStore;
using Microsoft.AspNetCore.Http;
using Minio.DataModel.Result;

namespace AudioProcessor.Tests;

public sealed class FakeFileStoreService : IFileStoreService
{
    public ConcurrentBag<string> DeletedKeys { get; } = new();

    public Task UploadAsync(IFormFile file, string key)
    {
        return Task.CompletedTask;
    }

    public Task UploadAsync(Stream stream, string key, string contentType)
    {
        return Task.CompletedTask;
    }

    public Task<Stream> DownloadAsync(string key)
    {
        return Task.FromResult<Stream>(CreateMinimalWavStream());
    }

    private static MemoryStream CreateMinimalWavStream()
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

        var ms = new MemoryStream();
        using (var writer = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true))
        {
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
        }

        ms.Position = 0;
        return ms;
    }

    public Task<ListAllMyBucketsResult> ListBuckets()
    {
        throw new NotImplementedException("Buckets not required in tests.");
    }

    public Task DeleteAsync(string key)
    {
        DeletedKeys.Add(key);
        return Task.CompletedTask;
    }

    public string GetFileUrl(string key)
    {
        return $"http://localhost:9000/test/{key}";
    }
}
