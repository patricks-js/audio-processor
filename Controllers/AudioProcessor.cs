using Microsoft.AspNetCore.Mvc;

namespace AudioProcessor.Controllers;

[ApiController]
[Route("[controller]")]
public class AudioProcessor : ControllerBase
{
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] IFormFile file)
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

        var filename = $"{Guid.NewGuid()}{extension}";
        var path = Path.Combine("uploads", filename);

        Directory.CreateDirectory("uploads");

        await using var stream = System.IO.File.Create(path);
        await file.CopyToAsync(stream);

        return Ok();
    }
}