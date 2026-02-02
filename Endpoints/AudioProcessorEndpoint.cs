using AudioProcessor.Data;
using AudioProcessor.Data.Entities;
using AudioProcessor.Gateways.FileStore;
using AudioProcessor.UseCases;
using Microsoft.EntityFrameworkCore;

namespace AudioProcessor.Endpoints;

public static class AudioProcessorEndpoint
{
    public static void AudioProcessorEnpoints(this WebApplication app)
    {
        var route = app.MapGroup("audio").WithTags("AudioProcessor");

        route
            .MapPost("/upload", async (IFormFile file, UploadAudioFile uploadAudioFile, SaveAudioFile saveAudioFile) =>
            {
                try
                {
                    var uploadedAudio = await uploadAudioFile.Execute(file);

            var audioFile = new AudioFile
            {
                FileStoreUuid = uploadedAudio.FileUuid,
                Url = uploadedAudio.Url,
                PublicUrl = uploadedAudio.Url,
                Extension = uploadedAudio.Extension,
                OriginalFileName = Path.GetFileName(file.FileName),
                CreatedAt = DateTime.UtcNow
            };

                    await saveAudioFile.Execute(audioFile);

                    return Results.Ok(new
                    {
                        key = uploadedAudio.Key,
                        url = uploadedAudio.Url,
                        summary = uploadedAudio.Summary
                    });
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(ex.Message);
                }
            })
            .Accepts<IFormFile>("multipart/form-data")
            .DisableAntiforgery();

        route.MapGet("/buckets", async (FileStoreService storageService) =>
        {
            var buckets = await storageService.ListBuckets();
            return Results.Ok(new { buckets });
        });

        route.MapGet("/files", async (AppDbContext dbContext, int? limit, int? offset) =>
        {
            var safeLimit = Math.Clamp(limit ?? 20, 1, 100);
            var safeOffset = Math.Max(offset ?? 0, 0);

            var total = await dbContext.AudioFiles.CountAsync();

            var files = await dbContext.AudioFiles
                .OrderByDescending(file => file.CreatedAt)
                .Skip(safeOffset)
                .Take(safeLimit)
                .Select(file => new
                {
                    id = file.Id,
                    fileStoreUuid = file.FileStoreUuid,
                    url = file.Url,
                    publicUrl = file.PublicUrl,
                    extension = file.Extension,
                    originalFileName = file.OriginalFileName,
                    createdAt = file.CreatedAt
                })
                .ToListAsync();

            return Results.Ok(new
            {
                total,
                limit = safeLimit,
                offset = safeOffset,
                files
            });
        });
    }
}
