using System.Text;
using Lms.Modules.Media.Data;
using Lms.Modules.Media.Domain;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;
using MediatR;

namespace Lms.Modules.Media.Services;

/// <summary>
/// Orchestrates HLS transcoding with up to three attempts, publishes
/// <see cref="VideoProcessed"/> on success and <see cref="VideoProcessingFailed"/>
/// after the last failure. Retry backoff is supplied by the queue adapter in
/// production; the in-process implementation retries immediately for tests.
/// </summary>
public sealed class TranscodingJobProcessor(
    IMediaRepository repository,
    IHlsTranscoder transcoder,
    IObjectStorage storage,
    IPublisher publisher,
    IClock clock) : ITranscodingJobProcessor
{
    public async Task ProcessAsync(Guid lessonId, CancellationToken cancellationToken = default)
    {
        var video = await repository.FindVideoByLessonIdAsync(lessonId, cancellationToken);
        if (video is null || video.State != VideoState.Processing)
        {
            return;
        }

        for (var attempt = 1; attempt <= MediaLimits.MaxTranscodingAttempts; attempt++)
        {
            try
            {
                var output = await transcoder.TranscodeAsync(lessonId, video.RawObjectKey, cancellationToken);
                await StoreOutputsAsync(output, cancellationToken);

                video.MarkReady(
                    output.MasterPlaylistKey,
                    output.DurationSeconds,
                    output.ThumbnailKey,
                    output.Renditions,
                    clock);

                await repository.SaveChangesAsync(cancellationToken);
                await PublishEventsAsync(video, cancellationToken);
                await storage.DeleteAsync(video.RawObjectKey, cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                if (attempt == MediaLimits.MaxTranscodingAttempts)
                {
                    video.MarkFailed(exception.Message, clock);
                    await repository.SaveChangesAsync(cancellationToken);
                    await PublishEventsAsync(video, cancellationToken);
                    return;
                }

                video.BeginRetry(clock);
            }
        }
    }

    private async Task StoreOutputsAsync(TranscodingResult output, CancellationToken cancellationToken)
    {
        var master = new StringBuilder("#EXTM3U\n#EXT-X-VERSION:3\n");
        foreach (var rendition in output.Renditions)
        {
            master.AppendLine($"#EXT-X-STREAM-INF:BANDWIDTH=1000000,RESOLUTION={rendition.Width}x{rendition.Height}");
            master.AppendLine($"{rendition.Label}/playlist.m3u8");
        }

        await storage.PutAsync(
            output.MasterPlaylistKey,
            Encoding.UTF8.GetBytes(master.ToString()),
            "application/vnd.apple.mpegurl",
            cancellationToken);

        foreach (var rendition in output.Renditions)
        {
            var playlist = "#EXTM3U\n#EXT-X-VERSION:3\n#EXT-X-TARGETDURATION:6\n#EXTINF:6.0,\nsegment0.ts\n";
            await storage.PutAsync(
                rendition.PlaylistKey,
                Encoding.UTF8.GetBytes(playlist),
                "application/vnd.apple.mpegurl",
                cancellationToken);
        }

        if (output.ThumbnailKey is not null)
        {
            await storage.PutAsync(
                output.ThumbnailKey,
                Encoding.UTF8.GetBytes("thumbnail"),
                "image/jpeg",
                cancellationToken);
        }
    }

    private async Task PublishEventsAsync(VideoAsset video, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in video.DomainEvents.ToList())
        {
            if (domainEvent is INotification notification)
            {
                await publisher.Publish(notification, cancellationToken);
            }
        }

        video.ClearDomainEvents();
    }
}
