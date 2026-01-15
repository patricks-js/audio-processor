using AudioProcessor.Data.Entities;
using AudioProcessor.Gateways.FileStore;
using AudioProcessor.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace AudioProcessor.Controllers;

[ApiController]
[Route("[controller]")]
public class AudioProcessor : ControllerBase
{
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromServices] FileStoreService storageService, [FromServices] SaveAudioFile audioFileService)
    {
        try 
        {
            const long maxSize = 1024 * 1024 * 10; // 10 MB
            switch (file.Length)
            {
                case 0:
                    return BadRequest("No file provided.");
                case > maxSize:
                    return BadRequest("File too large");
            }

            var allowedExtensions = new[] { ".wav", ".mp3" };
            var allowedMimeTypes = new[] { "audio/mpeg", "audio/wav", "audio/x-wav" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension) || !allowedMimeTypes.Contains(file.ContentType))
            {
                return BadRequest("Invalid file format.");
            }

            var fileUuid = Guid.NewGuid();
            var key = $"audio/{fileUuid}{extension}";

            await storageService.UploadAsync(file, key);

            var url = storageService.GetFileUrl(key);

            var audioFile = new AudioFile
            {
                FileStoreUuid = fileUuid,
                Url = url,
                Extension = extension,
                CreatedAt = DateTime.UtcNow
            };

            await audioFileService.Execute(audioFile);

            return Ok(new { key, url });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message); // A Controller faz a ponte para o HTTP
        }
        
    }

    [HttpGet("buckets")]
    public async Task<IActionResult> GetBuckets([FromServices] FileStoreService storageService)
    {
        var buckets = await storageService.ListBuckets();
        return Ok(new { buckets });
    }
}