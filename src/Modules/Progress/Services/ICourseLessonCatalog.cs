namespace Lms.Modules.Progress.Services;

/// <summary>One non-deleted lesson in a course, ordered for resume/progress calculations.</summary>
public sealed record CourseLessonInfo(
    Guid LessonId,
    Guid CourseId,
    int SectionSortOrder,
    int SortOrder,
    int DurationSeconds);

/// <summary>
/// Clean seam over the course catalog. Progress must not reference Courses, so the
/// host adapter sources lesson metadata from the Courses module while tests use
/// the in-memory implementation.
/// </summary>
public interface ICourseLessonCatalog
{
    Task<CourseLessonInfo?> FindLessonAsync(Guid lessonId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseLessonInfo>> GetLessonsAsync(Guid courseId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<CourseLessonInfo>>> GetLessonsByCoursesAsync(
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default);
}

/// <summary>Default catalog: assumes no lessons until the host adapter is wired.</summary>
public sealed class InMemoryCourseLessonCatalog : ICourseLessonCatalog
{
    private readonly Dictionary<Guid, CourseLessonInfo> _lessons = new();
    private readonly Dictionary<Guid, List<CourseLessonInfo>> _lessonsByCourse = new();

    public void Set(CourseLessonInfo lesson)
    {
        _lessons[lesson.LessonId] = lesson;

        if (!_lessonsByCourse.TryGetValue(lesson.CourseId, out var lessons))
        {
            lessons = [];
            _lessonsByCourse[lesson.CourseId] = lessons;
        }

        lessons.Add(lesson);
    }

    public void SetRange(IEnumerable<CourseLessonInfo> lessons)
    {
        foreach (var lesson in lessons)
        {
            Set(lesson);
        }
    }

    public Task<CourseLessonInfo?> FindLessonAsync(Guid lessonId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_lessons.TryGetValue(lessonId, out var lesson) ? lesson : null);

    public Task<IReadOnlyList<CourseLessonInfo>> GetLessonsAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        if (!_lessonsByCourse.TryGetValue(courseId, out var lessons))
        {
            return Task.FromResult<IReadOnlyList<CourseLessonInfo>>([]);
        }

        var ordered = lessons
            .OrderBy(l => l.SectionSortOrder)
            .ThenBy(l => l.SortOrder)
            .ThenBy(l => l.LessonId)
            .ToList();

        return Task.FromResult<IReadOnlyList<CourseLessonInfo>>(ordered);
    }

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<CourseLessonInfo>>> GetLessonsByCoursesAsync(
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<Guid, IReadOnlyList<CourseLessonInfo>>();
        foreach (var courseId in courseIds.Distinct())
        {
            result[courseId] = _lessonsByCourse.TryGetValue(courseId, out var lessons)
                ? lessons
                    .OrderBy(l => l.SectionSortOrder)
                    .ThenBy(l => l.SortOrder)
                    .ThenBy(l => l.LessonId)
                    .ToList()
                : [];
        }

        return Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<CourseLessonInfo>>>(result);
    }
}