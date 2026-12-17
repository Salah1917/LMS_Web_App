using Lms.Modules.Media.Domain;

namespace Lms.Modules.Media.Services;

/// <summary>
/// Deterministic stand-in for FFmpeg transcoding. Models rendition planning,
/// duration and failure injection so application behavior is fully testable
/// without spawning external processes.
/// </summary>
public sealed class StubHlsTranscoder : IHlsTranscoder
{
    public int SourceWidth { get; set; } = 1920;
    public int SourceHeight { get; set; } = 1080;
    public int DurationSeconds { get; set; } = 600;
    public bool FailNextTranscode { get; set; }
    public int FailuresRemaining { get; set; }

    public Task<TranscodingResult> TranscodeAsync(
        Guid lessonId,
        string rawObjectKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (FailuresRemaining > 0)
        {
            FailuresRemaining--;
            throw new InvalidOperationException("Simulated FFmpeg transcoding failure.");
        }

        if (FailNextTranscode)
        {
            FailNextTranscode = false;
            throw new InvalidOperationException("Simulated FFmpeg transcoding failure.");
        }

        if (string.IsNullOrWhiteSpace(rawObjectKey))
        {
            throw new ArgumentException("A raw object key is required.", nameof(rawObjectKey));
        }

        var renditions = HlsRenditionPlanner.Plan(lessonId, SourceWidth, SourceHeight);
        if (renditions.Count == 0)
        {
            throw new InvalidOperationException("The source resolution is too small to produce any rendition.");
        }

        return Task.FromResult(new TranscodingResult(
            DurationSeconds,
            HlsRenditionPlanner.MasterPlaylistKey(lessonId),
            HlsRenditionPlanner.ThumbnailKey(lessonId),
            renditions));
    }
}
