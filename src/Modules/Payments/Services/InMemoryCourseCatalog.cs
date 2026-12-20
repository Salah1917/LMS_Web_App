using System.Collections.Concurrent;

namespace Lms.Modules.Payments.Services;

/// <summary>
/// Configurable catalog used until the host wires a real Courses adapter.
/// Defaults are deliberately empty so checkout is rejected unless data is provided.
/// </summary>
public sealed class InMemoryCourseCatalog : ICourseCatalog
{
    private readonly ConcurrentDictionary<Guid, CoursePriceInfo> _courses = new();

    public void Set(CoursePriceInfo course) => _courses[course.CourseId] = course;

    public void Remove(Guid courseId) => _courses.TryRemove(courseId, out _);

    public Task<CoursePriceInfo?> GetAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        _courses.TryGetValue(courseId, out var course);
        return Task.FromResult(course);
    }
}
