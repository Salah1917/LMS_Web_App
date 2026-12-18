using System.Collections.Concurrent;

namespace Lms.Modules.Enrollment.Services;

/// <summary>
/// Deterministic progress stub. Tracks call count so batching can be asserted in
/// tests; returns zero progress for courses without a configured snapshot.
/// </summary>
public sealed class InMemoryProgressLookup : IProgressLookup
{
    private readonly ConcurrentDictionary<(Guid UserId, Guid CourseId), CourseProgressSnapshot> _snapshots = new();

    public int CallCount { get; private set; }

    public void Set(
        Guid userId,
        Guid courseId,
        CourseProgressSnapshot snapshot) => _snapshots[(userId, courseId)] = snapshot;

    public Task<IReadOnlyDictionary<Guid, CourseProgressSnapshot>> GetProgressAsync(
        Guid userId,
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        CallCount++;

        var result = new Dictionary<Guid, CourseProgressSnapshot>();
        foreach (var courseId in courseIds)
        {
            result[courseId] = _snapshots.TryGetValue((userId, courseId), out var snapshot)
                ? snapshot
                : new CourseProgressSnapshot(0m, null, DateTimeOffset.MinValue, null);
        }

        return Task.FromResult<IReadOnlyDictionary<Guid, CourseProgressSnapshot>>(result);
    }
}
