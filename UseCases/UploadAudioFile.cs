using AudioProcessor.Gateways.AudioCompress;
using AudioProcessor.Gateways.FileStore;
using Microsoft.AspNetCore.Http;

namespace AudioProcessor.UseCases;

public record UploadAudioResult(Guid FileUuid, string Url, string Extension, string Key, string Summary);

public class UploadAudioFile(
    IFileStoreService fileStoreService,
    AudioCompressService audioCompressService,
    ExtractAudioSummary extractAudioSummary)
{
    public async Task<UploadAudioResult> Execute(
        IFormFile file,
        IProgress<ProcessingEvent>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var isAudioFileValid = ValidateAudioFile.IsAudioFileValid(file);
        if (!isAudioFileValid)
            throw new ArgumentException($"Invalid file provided.");

        var extension = ValidateAudioFile.GetFileExtension(file);
        var inputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{extension}");

        try
        {
            await using var inputStream = File.Create(inputPath);
            await file.CopyToAsync(inputStream, cancellationToken);
        }
        catch
        {
            if (File.Exists(inputPath))
                File.Delete(inputPath);
            throw;
        }

        var originalFileName = Path.GetFileName(file.FileName);
        return await ExecuteFromPath(inputPath, originalFileName, progress, cancellationToken);
    }

    public async Task<UploadAudioResult> ExecuteFromPath(
        string inputPath,
        string originalFileName,
        IProgress<ProcessingEvent>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var outputPath = string.Empty;

        try
        {
            progress?.Report(new ProcessingEvent("compressing_started", "Starting compression."));
            progress?.Report(new ProcessingEvent("summarizing_started", "Starting summarization."));

            var summaryTask = extractAudioSummary.Execute(inputPath, cancellationToken);
            var compressTask = audioCompressService.CompressFile(inputPath);

            outputPath = await compressTask;
            progress?.Report(new ProcessingEvent("compressing_completed", "Compression finished."));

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

            progress?.Report(new ProcessingEvent("uploading_started", "Uploading compressed file.", new
            {
                key,
                originalFileName
            }));
            var uploadTask = fileStoreService.UploadAsync(compressedFormFile, key);

            var summary = await summaryTask;
            progress?.Report(new ProcessingEvent("summarizing_completed", "Summarization finished."));

            await uploadTask;
            progress?.Report(new ProcessingEvent("uploading_completed", "Upload finished."));

            var url = fileStoreService.GetFileUrl(key);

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
