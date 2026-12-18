using Lms.Modules.Courses.Data;
using Lms.Modules.Enrollment;
using Lms.Modules.Enrollment.Services;
using Lms.Modules.Progress;
using Lms.Modules.Progress.Contracts;
using Lms.Modules.Progress.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Api.Progress;

/// <summary>
/// Adapts the batched Progress facade to Enrollment's My Learning seam so a
/// single request performs one Progress batch query instead of one per course.
/// </summary>
internal sealed class ProgressLookupAdapter(IProgressApi progress) : IProgressLookup
{
    public async Task<IReadOnlyDictionary<Guid, CourseProgressSnapshot>> GetProgressAsync(
        Guid userId,
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        var result = await progress.GetProgressBatchAsync(userId, courseIds, cancellationToken);
        if (!result.IsSuccess)
        {
            return new Dictionary<Guid, CourseProgressSnapshot>();
        }

        return result.Value.ToDictionary(
            entry => entry.Key,
            entry => new CourseProgressSnapshot(
                entry.Value.Percent,
                entry.Value.LastLessonId,
                entry.Value.LastActivityAt,
                entry.Value.CompletedAt));
    }
}

/// <summary>
/// Delegates Progress's access checks to Enrollment's public access service so
/// authorization stays in one place (enrollment, subscription or instructor).
/// </summary>
internal sealed class EnrollmentAccessAdapter(IEnrollmentApi enrollment) : IEnrollmentAccess
{
    public Task<bool> CanAccessCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        enrollment.CanAccess(userId, courseId, cancellationToken);
}

/// <summary>
/// Sources lesson metadata from the Courses module through its DbContext. Progress
/// itself only references SharedKernel and its own seams; this adapter lives in
/// the composition root.
/// </summary>
internal sealed class CourseLessonCatalogAdapter(CoursesDbContext courses) : ICourseLessonCatalog
{
    public Task<CourseLessonInfo?> FindLessonAsync(
        Guid lessonId,
        CancellationToken cancellationToken = default) =>
        courses.Lessons
            .AsNoTracking()
            .Where(lesson => lesson.Id == lessonId)
            .Select(lesson => new CourseLessonInfo(
                lesson.Id,
                lesson.Section!.CourseId,
                lesson.Section!.SortOrder,
                lesson.SortOrder,
                lesson.DurationSeconds))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<CourseLessonInfo>> GetLessonsAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var lessons = await courses.Lessons
            .AsNoTracking()
            .Where(lesson => lesson.Section!.CourseId == courseId)
            .OrderBy(lesson => lesson.Section!.SortOrder)
            .ThenBy(lesson => lesson.SortOrder)
            .ThenBy(lesson => lesson.Id)
            .Select(lesson => new CourseLessonInfo(
                lesson.Id,
                lesson.Section!.CourseId,
                lesson.Section!.SortOrder,
                lesson.SortOrder,
                lesson.DurationSeconds))
            .ToListAsync(cancellationToken);

        return lessons;
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<CourseLessonInfo>>> GetLessonsByCoursesAsync(
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        var lessons = await courses.Lessons
            .AsNoTracking()
            .Where(lesson => courseIds.Contains(lesson.Section!.CourseId))
            .OrderBy(lesson => lesson.Section!.CourseId)
            .ThenBy(lesson => lesson.Section!.SortOrder)
            .ThenBy(lesson => lesson.SortOrder)
            .ThenBy(lesson => lesson.Id)
            .Select(lesson => new CourseLessonInfo(
                lesson.Id,
                lesson.Section!.CourseId,
                lesson.Section!.SortOrder,
                lesson.SortOrder,
                lesson.DurationSeconds))
            .ToListAsync(cancellationToken);

        var result = lessons
            .GroupBy(lesson => lesson.CourseId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<CourseLessonInfo>)group.ToList());

        return result;
    }
}

/// <summary>
/// Replaces Progress's in-memory stubs with the real cross-module adapters.
/// Call once from the host after registering all modules.
/// </summary>
public static class ProgressHostCollectionExtensions
{
    public static IServiceCollection AddProgressIntegration(this IServiceCollection services)
    {
        services.RemoveAll<IProgressLookup>();
        services.AddSingleton<IProgressLookup, ProgressLookupAdapter>();

        services.RemoveAll<IEnrollmentAccess>();
        services.AddSingleton<IEnrollmentAccess, EnrollmentAccessAdapter>();

        services.RemoveAll<ICourseLessonCatalog>();
        services.AddSingleton<ICourseLessonCatalog, CourseLessonCatalogAdapter>();

        return services;
    }
}