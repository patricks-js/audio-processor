using AudioProcessor.Data;
using AudioProcessor.Data.Entities;
using AudioProcessor.Gateways.AudioFilter;
using AudioProcessor.Gateways.FileStore;
using AudioProcessor.UseCases;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AudioProcessor.Endpoints;

public static class AudioProcessorEndpoint
{
    private static readonly JsonSerializerOptions SseJsonOptions = new(JsonSerializerDefaults.Web);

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
                        Summary = uploadedAudio.Summary,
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

        route
            .MapPost("/upload/async", async (
                IFormFile file,
                AudioJobStore jobStore,
                IBackgroundJobQueue queue,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    _ = ValidateAudioFile.IsAudioFileValid(file);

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
                    var job = jobStore.CreateJob();
                    
                    jobStore.AppendEvent(job.Id, new ProcessingEvent("queued", "Job queued."));

                    await queue.QueueBackgroundWorkItemAsync(new AudioProcessingJob(job.Id, inputPath, originalFileName));

                    return Results.Accepted($"/audio/upload/{job.Id}", new { jobId = job.Id });
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(ex.Message);
                }
            })
            .Accepts<IFormFile>("multipart/form-data")
            .DisableAntiforgery();

        route.MapGet("/upload/{jobId:guid}/events", async (
            Guid jobId,
            HttpContext httpContext,
            AudioJobStore jobStore,
            CancellationToken cancellationToken) =>
        {
            if (!jobStore.TryGetJob(jobId, out var job))
                return Results.NotFound(new { message = "Job not found." });

            var response = httpContext.Response;
            response.Headers.ContentType = "text/event-stream";
            response.Headers.CacheControl = "no-cache";
            response.Headers.Connection = "keep-alive";
            response.Headers["X-Accel-Buffering"] = "no";

            await response.Body.FlushAsync(cancellationToken);

            var snapshot = jobStore.GetEventsSnapshot(job);
            foreach (var processingEvent in snapshot)
                await WriteSseEvent(response, processingEvent, cancellationToken);

            if (jobStore.GetStatus(job) is AudioJobStatus.Completed or AudioJobStatus.Failed)
                return Results.Empty;

            var reader = job.EventChannel.Reader;
            while (await reader.WaitToReadAsync(cancellationToken))
            {
                while (reader.TryRead(out var processingEvent))
                    await WriteSseEvent(response, processingEvent, cancellationToken);

                if (jobStore.GetStatus(job) is AudioJobStatus.Completed or AudioJobStatus.Failed)
                    break;
            }

            return Results.Empty;
        });

        route.MapGet("/buckets", async (IFileStoreService storageService) =>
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
                    summary = file.Summary,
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

        route.MapGet("/files/{id:long}", async (long id, AppDbContext dbContext) =>
        {
            var file = await dbContext.AudioFiles
                .Where(audio => audio.Id == id)
                .Select(audio => new
                {
                    id = audio.Id,
                    fileStoreUuid = audio.FileStoreUuid,
                    url = audio.Url,
                    publicUrl = audio.PublicUrl,
                    extension = audio.Extension,
                    originalFileName = audio.OriginalFileName,
                    summary = audio.Summary,
                    createdAt = audio.CreatedAt
                })
                .FirstOrDefaultAsync();

            return file is null
                ? Results.NotFound(new { message = "Audio not found." })
                : Results.Ok(file);
        });

        route.MapPost("/files/{id:long}/filter", async (
            long id,
            AppDbContext dbContext,
            IFileStoreService fileStoreService,
            AudioFilterService audioFilterService) =>
        {
            var audioFile = await dbContext.AudioFiles
                .FirstOrDefaultAsync(file => file.Id == id);

            if (audioFile is null)
                return Results.NotFound(new { message = "Audio not found." });

            var sourceKey = $"audio/{audioFile.FileStoreUuid}{audioFile.Extension}";
            string? tempInputPath = null;
            string? filteredPath = null;

            try
            {
                await using var sourceStream = await fileStoreService.DownloadAsync(sourceKey);
                tempInputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{audioFile.Extension}");
                await using (var fileStream = File.Create(tempInputPath))
                {
                    await sourceStream.CopyToAsync(fileStream);
                }

                filteredPath = await audioFilterService.ApplyFilter(tempInputPath);

                var newUuid = Guid.NewGuid();
                var newKey = $"audio/{newUuid}.m4a";

                await using (var uploadStream = File.OpenRead(filteredPath))
                {
                    await fileStoreService.UploadAsync(uploadStream, newKey, "audio/mp4");
                }

                var newFile = new AudioFile
                {
                    FileStoreUuid = newUuid,
                    Url = fileStoreService.GetFileUrl(newKey),
                    PublicUrl = fileStoreService.GetFileUrl(newKey),
                    Extension = ".m4a",
                    OriginalFileName = $"filtered_{audioFile.OriginalFileName}",
                    Summary = audioFile.Summary,
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.AudioFiles.Add(newFile);
                await dbContext.SaveChangesAsync();

                return Results.Ok(new
                {
                    id = newFile.Id,
                    fileStoreUuid = newFile.FileStoreUuid,
                    url = newFile.Url,
                    publicUrl = newFile.PublicUrl,
                    extension = newFile.Extension,
                    originalFileName = newFile.OriginalFileName,
                    summary = newFile.Summary,
                    createdAt = newFile.CreatedAt
                });
            }
            finally
            {
                if (tempInputPath is not null && File.Exists(tempInputPath))
                    File.Delete(tempInputPath);
                if (filteredPath is not null && File.Exists(filteredPath))
                    File.Delete(filteredPath);
            }
        });

        route.MapDelete("/files/{id:long}", async (
            long id,
            AppDbContext dbContext,
            IFileStoreService fileStoreService) =>
        {
            var audioFile = await dbContext.AudioFiles
                .FirstOrDefaultAsync(file => file.Id == id);

            if (audioFile is null)
                return Results.NotFound(new { message = "Audio not found." });

            var key = $"audio/{audioFile.FileStoreUuid}{audioFile.Extension}";

            try
            {
                await fileStoreService.DeleteAsync(key);
            }
            catch (Exception ex)
            {
                return Results.Problem($"Failed to delete object from bucket: {ex.Message}");
            }

            dbContext.AudioFiles.Remove(audioFile);
            await dbContext.SaveChangesAsync();

            return Results.NoContent();
        });
    }

    private static async Task WriteSseEvent(
        HttpResponse response,
        ProcessingEvent processingEvent,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(processingEvent, SseJsonOptions);
        await response.WriteAsync($"event: {processingEvent.Stage}\n", cancellationToken);
        await response.WriteAsync($"data: {payload}\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }
}
