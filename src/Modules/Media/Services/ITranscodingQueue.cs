namespace Lms.Modules.Media.Services;

/// <summary>
/// Background work seam for HLS transcoding. Production maps this to the
/// Hangfire <c>video</c> queue; tests use the in-memory channel implementation.
/// </summary>
public interface ITranscodingQueue
{
    ValueTask EnqueueAsync(Guid lessonId, CancellationToken cancellationToken = default);
    IAsyncEnumerable<Guid> ReadAsync(CancellationToken cancellationToken);
}
