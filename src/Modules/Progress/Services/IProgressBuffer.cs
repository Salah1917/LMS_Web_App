namespace Lms.Modules.Progress.Services;

/// <summary>A position update queued for the periodic progress flush.</summary>
public sealed record ProgressPositionUpdate(
    Guid UserId,
    Guid LessonId,
    Guid CourseId,
    double PositionSeconds,
    double DurationSeconds);

/// <summary>
/// Buffers non-critical position updates and flushes them on a timer (or on
/// demand). Completions bypass the buffer and persist immediately so access and
/// events stay consistent.
/// </summary>
public interface IProgressBuffer
{
    void Track(ProgressPositionUpdate update);

    Task FlushAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Application write port used by the buffer flusher to persist queued positions.
/// </summary>
public interface IProgressWriter
{
    Task ApplyPositionUpdateAsync(ProgressPositionUpdate update, CancellationToken cancellationToken = default);
}