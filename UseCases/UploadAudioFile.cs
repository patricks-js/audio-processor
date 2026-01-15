using AudioProcessor.Data.Entities;
using AudioProcessor.Gateways.FileStore;
using Microsoft.AspNetCore.Mvc;

namespace AudioProcessor.UseCases;

public class UploadAudioFile([FromServices] FileStoreService fileStoreService)
{
    public async Task<object> Execute(IFormFile file)
    {
        const long maxSize = 1024 * 1024 * 10; // 10 MB

        if (file == null || file.Length == 0)
            throw new ArgumentException("No file provided.");

        if (file.Length > maxSize)
            throw new InvalidOperationException("File too large.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExtensions = new[] { ".wav", ".mp3" };
        
        if (!allowedExtensions.Contains(extension))
            throw new FormatException("Invalid file format.");

        var fileUuid = Guid.NewGuid();
        var key = $"audio/{fileUuid}{extension}";

        await fileStoreService.UploadAsync(file, key);

        var url = fileStoreService.GetFileUrl(key);
        // var audioFile = new AudioFile()
        // {
        //     FileStoreUuid = fileUuid,
        //     Url = url,
        //     Extension = extension,
        //     CreatedAt = DateTime.UtcNow
        // };
        return new { FileUuid = fileUuid, Url = url, Extension = extension };
    }
}