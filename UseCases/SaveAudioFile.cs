using AudioProcessor.Data;
using AudioProcessor.Data.Entities;

namespace AudioProcessor.UseCases;

public class SaveAudioFile(AppDbContext dbContext)
{
    public async Task Execute(AudioFile audioFile)
    {
        await dbContext.AudioFiles.AddAsync(audioFile);
        await dbContext.SaveChangesAsync();
    }
}