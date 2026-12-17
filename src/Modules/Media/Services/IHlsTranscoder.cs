using Lms.Modules.Media.Domain;

namespace Lms.Modules.Media.Services;

/// <summary>Output of the HLS transcoding pipeline.</summary>
public sealed record TranscodingResult(
    int DurationSeconds,
    string MasterPlaylistKey,
    string? ThumbnailKey,
    IReadOnlyList<RenditionDescriptor> Renditions);

/// <summary>
/// Seam over the FFmpeg/HLS pipeline. The production adapter runs FFmpeg; tests
/// use a deterministic stub. No process or codec details leak into the application.
/// </summary>
public interface IHlsTranscoder
{
    Task<TranscodingResult> TranscodeAsync(
        Guid lessonId,
        string rawObjectKey,
        CancellationToken cancellationToken = default);
}
