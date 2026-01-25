using AudioProcessor.Gateways.AudioCompress;
using AudioProcessor.Gateways.FileStore;
using Microsoft.AspNetCore.Http;

namespace AudioProcessor.UseCases;

public record UploadAudioResult(Guid FileUuid, string Url, string Extension, string Key, string Summary);

public class UploadAudioFile(
    FileStoreService fileStoreService,
    AudioCompressService audioCompressService,
    ExtractAudioSummary extractAudioSummary)
{
    public async Task<UploadAudioResult> Execute(IFormFile file)
    {
        var isAudioFileValid = ValidateAudioFile.IsAudioFileValid(file);
        if (!isAudioFileValid)
            throw new ArgumentException($"Invalid file provided.");
        
        var extension = ValidateAudioFile.GetFileExtension(file);
        var inputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{extension}");
        var outputPath = string.Empty;

        try
        {
            await using (var inputStream = File.Create(inputPath))
            {
                await file.CopyToAsync(inputStream);
            }

            outputPath = await audioCompressService.CompressFile(inputPath);
            var compressedExtension = Path.GetExtension(outputPath).ToLowerInvariant();
            var fileUuid = Guid.NewGuid();
            var key = $"audio/{fileUuid}{compressedExtension}";

            await using var compressedStream = File.OpenRead(outputPath);
            var compressedFormFile = new FormFile(
                compressedStream,
                0,
                compressedStream.Length,
                "file",
                Path.GetFileName(outputPath))
            {
                Headers = new HeaderDictionary(),
                ContentType = "audio/aac"
            };

            var summaryTask = extractAudioSummary.Execute(outputPath);
            var uploadTask = fileStoreService.UploadAsync(compressedFormFile, key);

            await Task.WhenAll(summaryTask, uploadTask);

            var url = fileStoreService.GetFileUrl(key);
            var summary = await summaryTask;

            return new UploadAudioResult(fileUuid, url, compressedExtension, key, summary);
        }
        finally
        {
            if (File.Exists(inputPath))
                File.Delete(inputPath);
            if (!string.IsNullOrEmpty(outputPath) && File.Exists(outputPath))
                File.Delete(outputPath);
        }
    }
}
