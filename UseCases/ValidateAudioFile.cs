namespace AudioProcessor.UseCases;

public static class ValidateAudioFile
{
    private const long MaxSize = 1024 * 1024 * 10; // 10 MB
 
    public static bool IsAudioFileValid(IFormFile file)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("No file provided.");

        if (file.Length > MaxSize)
            throw new InvalidOperationException("File too large.");
        
        var extension = GetFileExtension(file);
        var allowedExtensions = new[] { ".wav", ".mp3" };
        
        return !allowedExtensions.Contains(extension) ? throw new FormatException("Invalid file format.") : true;
    }

    public static string GetFileExtension(IFormFile file)
    {
        return Path.GetExtension(file.FileName).ToLowerInvariant();
    }
}