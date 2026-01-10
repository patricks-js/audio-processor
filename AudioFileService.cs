using AudioProcessor.Entities;

namespace AudioProcessor;

public class AudioFileService(AppDbContext dbContext)
{
    public async Task InsertAudioFileAsync(AudioFile audioFile)
    {
        await dbContext.AudioFiles.AddAsync(audioFile);
        await dbContext.SaveChangesAsync();
    }
}