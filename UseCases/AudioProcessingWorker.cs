using AudioProcessor.UseCases;

namespace AudioProcessor.UseCases;

public class AudioProcessingWorker(
    IBackgroundJobQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<AudioProcessingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("AudioProcessingWorker is starting.");

        try
        {
            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = stoppingToken
            };

            await Parallel.ForEachAsync(
                queue.DequeueAllAsync(stoppingToken),
                parallelOptions,
                async (job, token) =>
                {
                    await ProcessJobAsync(job, token);
                });
        }
        catch (OperationCanceledException)
        {
            // Graceful shutdown
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred in AudioProcessingWorker.");
        }
    }

    private async Task ProcessJobAsync(AudioProcessingJob job, CancellationToken token)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var uploader = scope.ServiceProvider.GetRequiredService<UploadAudioFile>();
            var saver = scope.ServiceProvider.GetRequiredService<SaveAudioFile>();
            var jobStore = scope.ServiceProvider.GetRequiredService<AudioJobStore>();

            var progress = new Progress<ProcessingEvent>(evt => jobStore.AppendEvent(job.JobId, evt));

            jobStore.AppendEvent(job.JobId, new ProcessingEvent("processing_started", "Processing started."));
            jobStore.SetStatus(job.JobId, AudioJobStatus.Processing);

            try
            {
                var result = await uploader.ExecuteFromPath(job.FilePath, job.OriginalFileName, progress, token);

                jobStore.AppendEvent(job.JobId, new ProcessingEvent("saving_started", "Persisting metadata."));
                jobStore.SetStatus(job.JobId, AudioJobStatus.Saving);

                var audioFile = new AudioProcessor.Data.Entities.AudioFile
                {
                    FileStoreUuid = result.FileUuid,
                    Url = result.Url,
                    PublicUrl = result.Url,
                    Extension = result.Extension,
                    OriginalFileName = job.OriginalFileName,
                    Summary = result.Summary,
                    CreatedAt = DateTime.UtcNow
                };

                await saver.Execute(audioFile);
                jobStore.AppendEvent(job.JobId, new ProcessingEvent("saving_completed", "Metadata saved."));

                jobStore.AppendEvent(job.JobId, new ProcessingEvent("completed", "Processing completed.", new
                {
                    result.Key,
                    result.Url,
                    result.Summary
                }));
                jobStore.SetStatus(job.JobId, AudioJobStatus.Completed, result);
            }
            catch (Exception ex)
            {
                jobStore.AppendEvent(job.JobId, new ProcessingEvent("failed", "Processing failed.", new
                {
                    error = ex.Message
                }));
                jobStore.SetStatus(job.JobId, AudioJobStatus.Failed, error: ex.Message);
                
                logger.LogError(ex, "Failed to process job {JobId}", job.JobId);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Fatal error processing job {JobId}", job.JobId);
        }
    }
}
