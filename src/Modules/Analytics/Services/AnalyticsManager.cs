using Lms.Modules.Analytics.Contracts;
using Lms.Modules.Analytics.Data;
using Lms.Modules.Analytics.Services;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Time;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Analytics.Services;

/// <summary>
/// Application facade for analytics. Computes instructor, student-export and
/// admin platform stats from the Analytics read models; never queries other
/// modules' tables directly.
/// </summary>
public sealed class AnalyticsManager(
    IAnalyticsRepository repository,
    ICacheProvider cache,
    IStudentProfileProvider studentProfiles,
    IPlatformStatsProvider platformStats,
    ICsvExportService csvExport,
    IClock clock,
    ILogger<AnalyticsManager> logger) : IAnalyticsApi
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(5);

    /// <inheritdoc cref="IAnalyticsApi.GetInstructorOverviewAsync"/>
    public async Task<Result<InstructorOverviewResponse>> GetInstructorOverviewAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        if (instructorId == Guid.Empty)
        {
            return Fail<InstructorOverviewResponse>("instructor_id_required", "An instructor id is required.", ErrorType.Validation);
        }

        var cacheKey = $"analytics:instructor_overview:{instructorId}";
        var cached = await cache.GetAsync<InstructorOverviewResponse>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            logger.LogDebug("Instructor overview cache hit for {InstructorId}", instructorId);
            return Success(cached);
        }

        logger.LogInformation("Computing instructor overview for {InstructorId}", instructorId);

        var courses = await repository.GetCourseMetricsByInstructorAsync(instructorId, cancellationToken);
        var totalStudents = await repository.CountTotalEnrollmentsByInstructorAsync(instructorId, cancellationToken);
        var totalRevenue = await repository.GetTotalRevenueByInstructorAsync(instructorId, cancellationToken);
        var averageRating = await repository.GetAverageRatingByInstructorAsync(instructorId, cancellationToken);

        var now = clock.UtcNow;
        var from = now.AddDays(-30).Date;
        var allTrend = await repository.GetDailyEnrollmentsAsync(null, from, now, cancellationToken);

        var courseIds = new HashSet<Guid>(courses.Select(c => c.CourseId));
        var trend = allTrend
            .Where(t => courseIds.Contains(t.CourseId))
            .GroupBy(t => t.DateKey)
            .OrderBy(g => g.Key)
            .Select(g => new DailyEnrollmentTrend(g.Key, g.Sum(t => t.EnrollmentCount)))
            .ToList();

        var response = new InstructorOverviewResponse(
            TotalStudents: totalStudents,
            TotalCourses: courses.Count,
            TotalRevenue: totalRevenue,
            PlatformFees: totalRevenue * 0.20m,
            AverageRating: averageRating,
            EnrollmentTrend: trend);

        await cache.SetAsync(cacheKey, response, CacheExpiration, cancellationToken);
        logger.LogDebug("Instructor overview cached for {InstructorId} ({TotalStudents} students, {TotalCourses} courses)", instructorId, response.TotalStudents, response.TotalCourses);
        return Success(response);
    }

    /// <inheritdoc cref="IAnalyticsApi.GetCourseAnalyticsAsync"/>
    public async Task<Result<CourseAnalyticsResponse>> GetCourseAnalyticsAsync(
        Guid instructorId,
        Guid courseId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        if (instructorId == Guid.Empty)
        {
            return Fail<CourseAnalyticsResponse>("instructor_id_required", "An instructor id is required.", ErrorType.Validation);
        }

        if (courseId == Guid.Empty)
        {
            return Fail<CourseAnalyticsResponse>("course_id_required", "A course id is required.", ErrorType.Validation);
        }

        var metrics = await repository.GetCourseMetricsAsync(courseId, cancellationToken);
        if (metrics is null)
        {
            return Fail<CourseAnalyticsResponse>("course_not_found", "Course analytics were not found.", ErrorType.NotFound);
        }

        if (metrics.InstructorId != instructorId)
        {
            logger.LogWarning("Course analytics access denied: {InstructorId} is not owner of {CourseId}", instructorId, courseId);
            return Fail<CourseAnalyticsResponse>("not_course_owner", "You do not own this course.", ErrorType.Forbidden);
        }

        logger.LogInformation("Retrieving course analytics for {CourseId} by {InstructorId} (from={From}, to={To})", courseId, instructorId, from, to);

        var now = clock.UtcNow;
        var rangeFrom = from ?? now.AddDays(-30).Date;
        var rangeTo = to ?? now;

        var enrollmentsPerDay = await repository.GetDailyEnrollmentsAsync(courseId, rangeFrom, rangeTo, cancellationToken);
        var lessonMetrics = await repository.GetLessonMetricsByCourseAsync(courseId, cancellationToken);
        var ratingDistribution = await GetRatingDistributionAsync(courseId, cancellationToken);

        var response = new CourseAnalyticsResponse(
            CourseId: courseId,
            TotalEnrollments: metrics.TotalEnrollments,
            TotalCompletions: metrics.TotalCompletions,
            CompletionRate: metrics.CompletionRate,
            AverageProgress: metrics.CompletionRate,
            TotalRevenue: metrics.TotalRevenue,
            NetRevenue: metrics.NetRevenue,
            Currency: metrics.Currency,
            EnrollmentsPerDay: enrollmentsPerDay.Select(e => new DailyEnrollmentTrend(e.DateKey, e.EnrollmentCount)).ToList(),
            LessonDropOff: lessonMetrics.Select(l => new LessonDropOff(
                l.LessonId,
                l.StartedCount,
                l.CompletedCount,
                l.DropOffRate)).ToList(),
            RatingDistribution: ratingDistribution.Select(r => new RatingBucket(r.Rating, r.Count)).ToList());

        return Success(response);
    }

    /// <inheritdoc cref="IAnalyticsApi.GetCourseStudentsAsync"/>
    public async Task<Result<StudentListResponse>> GetCourseStudentsAsync(
        Guid instructorId,
        Guid courseId,
        string? search,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (instructorId == Guid.Empty)
        {
            return Fail<StudentListResponse>("instructor_id_required", "An instructor id is required.", ErrorType.Validation);
        }

        if (courseId == Guid.Empty)
        {
            return Fail<StudentListResponse>("course_id_required", "A course id is required.", ErrorType.Validation);
        }

        if (page < 1)
        {
            return Fail<StudentListResponse>("page_invalid", "Page must be at least one.", ErrorType.Validation);
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            return Fail<StudentListResponse>("page_size_invalid", $"Page size must be between one and {MaxPageSize}.", ErrorType.Validation);
        }

        var metrics = await repository.GetCourseMetricsAsync(courseId, cancellationToken);
        if (metrics is null)
        {
            return Fail<StudentListResponse>("course_not_found", "Course was not found.", ErrorType.NotFound);
        }

        if (metrics.InstructorId != instructorId)
        {
            logger.LogWarning("Course students access denied: {InstructorId} is not owner of {CourseId}", instructorId, courseId);
            return Fail<StudentListResponse>("not_course_owner", "You do not own this course.", ErrorType.Forbidden);
        }

        logger.LogInformation("Retrieving students for {CourseId} by {InstructorId} (page={Page}, pageSize={PageSize}, search={Search})", courseId, instructorId, page, pageSize, search ?? "none");

        var studentIds = await repository.GetStudentIdsByCourseAsync(
            courseId,
            null,
            1,
            int.MaxValue,
            cancellationToken);

        var students = new List<StudentSummary>();
        foreach (var userId in studentIds)
        {
            var name = await studentProfiles.GetNameAsync(userId, cancellationToken);
            var avatarUrl = await studentProfiles.GetAvatarUrlAsync(userId, cancellationToken);
            students.Add(new StudentSummary(
                UserId: userId,
                Name: name ?? string.Empty,
                AvatarUrl: avatarUrl,
                CourseId: courseId,
                ProgressPercent: 0,
                LastActiveAt: null));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            students.RemoveAll(s => !s.Name.ToLowerInvariant().Contains(term));
        }

        students = sort switch
        {
            "name" => students.OrderBy(s => s.Name).ToList(),
            "name_desc" => students.OrderByDescending(s => s.Name).ToList(),
            _ => students.OrderBy(s => s.UserId).ToList(),
        };

        var totalCount = students.Count;
        var pageStudents = students
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Success(new StudentListResponse(pageStudents, page, pageSize, totalCount));
    }

    /// <inheritdoc cref="IAnalyticsApi.GetAdminPlatformStatsAsync"/>
    public async Task<Result<AdminPlatformStatsResponse>> GetAdminPlatformStatsAsync(
        CancellationToken cancellationToken = default)
    {
        var cacheKey = "analytics:admin_platform_stats";
        var cached = await cache.GetAsync<AdminPlatformStatsResponse>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return Success(cached);
        }

        var now = clock.UtcNow;
        var totalUsers = await platformStats.GetTotalUsersAsync(cancellationToken);
        var activeStudents = await platformStats.GetActiveStudents30dAsync(now.AddDays(-30).Date, cancellationToken);
        var publishedCourses = await repository.CountPublishedCoursesAsync(cancellationToken);
        var totalRevenue = await repository.GetTotalRevenueAsync(cancellationToken);
        var platformFees = await repository.GetTotalPlatformFeesAsync(cancellationToken);

        var topCourses = await repository.GetTopCoursesByEnrollmentsAsync(10, cancellationToken);
        var topInstructors = await GetTopInstructorsAsync(cancellationToken);

        var response = new AdminPlatformStatsResponse(
            TotalUsers: totalUsers,
            ActiveStudents30d: activeStudents,
            PublishedCourses: publishedCourses,
            TotalRevenue: totalRevenue,
            PlatformFees: platformFees,
            TopCourses: topCourses.Select(c => new TopCourse(
                c.CourseId,
                string.Empty,
                c.TotalEnrollments,
                c.NetRevenue)).ToList(),
            TopInstructors: topInstructors);

        await cache.SetAsync(cacheKey, response, CacheExpiration, cancellationToken);
        logger.LogDebug("Admin platform stats cached ({TotalUsers} users, {PublishedCourses} courses, {TotalRevenue:C} revenue)", response.TotalUsers, response.PublishedCourses, response.TotalRevenue);
        return Success(response);
    }

    /// <summary>Exports all students in a course to CSV.</summary>
    public async Task<Result<string>> ExportCourseStudentsToCsvAsync(
        Guid instructorId,
        Guid courseId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        if (instructorId == Guid.Empty)
        {
            return Result<string>.Failure(
                new Error("instructor_id_required", "An instructor id is required.", ErrorType.Validation));
        }

        if (courseId == Guid.Empty)
        {
            return Result<string>.Failure(
                new Error("course_id_required", "A course id is required.", ErrorType.Validation));
        }

        var metrics = await repository.GetCourseMetricsAsync(courseId, cancellationToken);
        if (metrics is null)
        {
            return Result<string>.Failure(
                new Error("course_not_found", "Course was not found.", ErrorType.NotFound));
        }

        if (metrics.InstructorId != instructorId)
        {
            logger.LogWarning("CSV export access denied: {InstructorId} is not owner of {CourseId}", instructorId, courseId);
            return Result<string>.Failure(
                new Error("not_course_owner", "You do not own this course.", ErrorType.Forbidden));
        }

        logger.LogInformation("Exporting students for {CourseId} to CSV by {InstructorId}", courseId, instructorId);

        var studentIds = await repository.GetStudentIdsByCourseAsync(
            courseId,
            null,
            1,
            int.MaxValue,
            cancellationToken);

        var students = new List<StudentSummary>();
        foreach (var userId in studentIds)
        {
            var name = await studentProfiles.GetNameAsync(userId, cancellationToken);
            var avatarUrl = await studentProfiles.GetAvatarUrlAsync(userId, cancellationToken);
            students.Add(new StudentSummary(
                UserId: userId,
                Name: name ?? string.Empty,
                AvatarUrl: avatarUrl,
                CourseId: courseId,
                ProgressPercent: 0,
                LastActiveAt: null));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            students.RemoveAll(s => !s.Name.ToLowerInvariant().Contains(term));
        }

        return Success(csvExport.ExportStudentsToCsv(students));
    }

    private async Task<IReadOnlyList<RatingBucket>> GetRatingDistributionAsync(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var distributions = await repository.GetRatingDistributionsByCourseAsync(courseId, cancellationToken);
        return distributions.Select(d => new RatingBucket(d.Rating, d.Count)).ToList();
    }

    private async Task<IReadOnlyList<TopInstructor>> GetTopInstructorsAsync(
        CancellationToken cancellationToken)
    {
        var allCourses = await repository.GetAllCourseMetricsAsync(cancellationToken);

        var byInstructor = allCourses
            .Where(c => c.InstructorId != Guid.Empty)
            .GroupBy(c => c.InstructorId)
            .Select(g => new
            {
                InstructorId = g.Key,
                Students = g.Sum(c => c.TotalEnrollments),
                Revenue = g.Sum(c => c.NetRevenue)
            })
            .OrderByDescending(x => x.Revenue)
            .ThenByDescending(x => x.Students)
            .Take(10)
            .ToList();

        return byInstructor.Select(x => new TopInstructor(
            x.InstructorId,
            string.Empty,
            x.Students,
            x.Revenue)).ToList();
    }

    private static Result<T> Fail<T>(string code, string description, ErrorType type = ErrorType.Failure) =>
        Result<T>.Failure(new Error(code, description, type));

    private static Result Fail(Error error) => Result.Failure(error);

    private static Result Success() => Result.Success();

    private static Result<T> Success<T>(T value) => Result<T>.Success(value);
}
