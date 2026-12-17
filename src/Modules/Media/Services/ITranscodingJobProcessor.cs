namespace Lms.Modules.Media.Services;

/// <summary>
/// Handles one queued transcoding job. Invoked by the hosted worker or directly
/// by tests; production maps it to the Hangfire <c>video</c> queue.
/// </summary>
public interface ITranscodingJobProcessor
{
    Task ProcessAsync(Guid lessonId, CancellationToken cancellationToken = default);
}
