using System.Collections.Concurrent;
using Lms.Modules.Progress.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Progress.Services;

/// <summary>
/// In-memory buffer used by tests and as the default until a durable flush
/// transport is supplied. Periodically coalesces position updates by lesson.
/// </summary>
public sealed class BufferingProgressBuffer(
    IServiceScopeFactory scopeFactory,
    ILogger<BufferingProgressBuffer> logger) : IProgressBuffer
{
    private readonly ConcurrentDictionary<(Guid UserId, Guid LessonId), ProgressPositionUpdate> _pending = new();

    public void Track(ProgressPositionUpdate update) =>
        _pending[(update.UserId, update.LessonId)] = update;

    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        var batch = _pending.Values.ToArray();
        if (batch.Length == 0)
        {
            return;
        }

        foreach (var update in batch)
        {
            _pending.TryRemove((update.UserId, update.LessonId), out _);
        }

        foreach (var update in batch)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var writer = scope.ServiceProvider.GetRequiredService<IProgressWriter>();
                await writer.ApplyPositionUpdateAsync(update, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to flush progress update for lesson {LessonId}.", update.LessonId);
                _pending[(update.UserId, update.LessonId)] = update;
            }
        }
    }
}