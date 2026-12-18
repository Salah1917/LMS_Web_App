using System.Collections.Concurrent;

namespace Lms.Modules.Enrollment.Services;

/// <summary>
/// Configurable catalog used until the host wires a real Courses adapter.
/// Defaults are deliberately empty so access is denied unless data is provided.
/// </summary>
public sealed class InMemoryCourseCatalog : ICourseCatalog
{
    private readonly ConcurrentDictionary<Guid, CourseAccessInfo> _courses = new();

    public void Set(CourseAccessInfo course) => _courses[course.CourseId] = course;

    public void Remove(Guid courseId) => _courses.TryRemove(courseId, out _);

    public Task<CourseAccessInfo?> GetAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        _courses.TryGetValue(courseId, out var course);
        return Task.FromResult(course);
    }

    public Task<IReadOnlyList<CourseAccessInfo>> GetManyAsync(
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        var result = courseIds
            .Where(_courses.ContainsKey)
            .Select(id => _courses[id])
            .ToList();
        return Task.FromResult<IReadOnlyList<CourseAccessInfo>>(result);
    }
}
