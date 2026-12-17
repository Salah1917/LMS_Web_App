using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lms.Modules.Media.Services;

/// <summary>
/// Background service that drains the transcoding queue. Low-concurrency by
/// design; production runs the same work on a dedicated Hangfire <c>video</c> worker.
/// </summary>
public sealed class TranscodingWorker(
    ITranscodingQueue queue,
    IServiceScopeFactory scopeFactory,
    IOptions<MediaOptions> options,
    ILogger<TranscodingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.AutoProcessTranscoding)
        {
            return;
        }

        await foreach (var lessonId in queue.ReadAsync(stoppingToken))
        {
            using var scope = scopeFactory.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<ITranscodingJobProcessor>();

            try
            {
                await processor.ProcessAsync(lessonId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Transcoding failed for lesson {LessonId}.", lessonId);
            }
        }
    }
}
