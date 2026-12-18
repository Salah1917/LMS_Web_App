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
    public async Task<CourseLessonInfo?> FindLessonAsync(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var lesson = await courses.Lessons
            .AsNoTracking()
            .Where(candidate => candidate.Id == lessonId)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.SectionId,
                candidate.SortOrder,
                candidate.DurationSeconds
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (lesson is null)
        {
            return null;
        }

        var section = await courses.Sections
            .AsNoTracking()
            .Where(candidate => candidate.Id == lesson.SectionId)
            .Select(candidate => new { candidate.CourseId, candidate.SortOrder })
            .FirstOrDefaultAsync(cancellationToken);

        return section is null
            ? null
            : new CourseLessonInfo(
                lesson.Id,
                section.CourseId,
                section.SortOrder,
                lesson.SortOrder,
                lesson.DurationSeconds);
    }

    public async Task<IReadOnlyList<CourseLessonInfo>> GetLessonsAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var sections = await courses.Sections
            .AsNoTracking()
            .Where(section => section.CourseId == courseId)
            .Select(section => new { section.Id, section.SortOrder })
            .ToDictionaryAsync(section => section.Id, section => section.SortOrder, cancellationToken);

        if (sections.Count == 0)
        {
            return [];
        }

        var lessons = await courses.Lessons
            .AsNoTracking()
            .Where(lesson => sections.ContainsKey(lesson.SectionId))
            .ToListAsync(cancellationToken);

        return lessons
            .Select(lesson => new CourseLessonInfo(
                lesson.Id,
                courseId,
                sections[lesson.SectionId],
                lesson.SortOrder,
                lesson.DurationSeconds))
            .OrderBy(lesson => lesson.SectionSortOrder)
            .ThenBy(lesson => lesson.SortOrder)
            .ThenBy(lesson => lesson.LessonId)
            .ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<CourseLessonInfo>>> GetLessonsByCoursesAsync(
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        var distinctCourseIds = courseIds.Distinct().ToList();
        var sections = await courses.Sections
            .AsNoTracking()
            .Where(section => distinctCourseIds.Contains(section.CourseId))
            .Select(section => new { section.Id, section.CourseId, section.SortOrder })
            .ToListAsync(cancellationToken);

        var result = distinctCourseIds.ToDictionary(
            courseId => courseId,
            courseId => (IReadOnlyList<CourseLessonInfo>)[]);

        if (sections.Count == 0)
        {
            return result;
        }

        var sectionInfo = sections.ToDictionary(
            section => section.Id,
            section => (section.CourseId, section.SortOrder));

        var lessons = await courses.Lessons
            .AsNoTracking()
            .Where(lesson => sectionInfo.ContainsKey(lesson.SectionId))
            .ToListAsync(cancellationToken);

        var projected = lessons
            .Select(lesson => new CourseLessonInfo(
                lesson.Id,
                sectionInfo[lesson.SectionId].CourseId,
                sectionInfo[lesson.SectionId].SortOrder,
                lesson.SortOrder,
                lesson.DurationSeconds))
            .ToList();

        var grouped = projected
            .GroupBy(lesson => lesson.CourseId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<CourseLessonInfo>)group
                    .OrderBy(lesson => lesson.SectionSortOrder)
                    .ThenBy(lesson => lesson.SortOrder)
                    .ThenBy(lesson => lesson.LessonId)
                    .ToList());

        return distinctCourseIds.ToDictionary(
            courseId => courseId,
            courseId => grouped.GetValueOrDefault(courseId) ?? (IReadOnlyList<CourseLessonInfo>)[]);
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