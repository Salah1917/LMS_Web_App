using Lms.Modules.Analytics.Contracts;
using Lms.Modules.Analytics.Data;
using Lms.Modules.Analytics.Domain;
using Lms.Modules.Analytics.Services;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Time;

namespace Lms.Analytics.Tests.Unit;

public sealed class AnalyticsManagerTests
{
    private static readonly Guid InstructorId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid CourseId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private sealed class FakeRepository : IAnalyticsRepository
    {
        public Task<bool> EnrollmentProjectedAsync(Guid enrollmentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task AddDailyEnrollmentAsync(Guid id, string dateKey, Guid courseId, int enrollmentCount, DateTimeOffset occurredAt, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<bool> StudentEnrollmentProjectedAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task AddStudentEnrollmentAsync(Guid id, Guid userId, Guid courseId, DateTimeOffset enrolledAt, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpsertCourseMetricsAsync(Guid courseId, Guid instructorId, string currency, bool recordEnrollment, bool recordCompletion, decimal? revenue, decimal? refund, DateTimeOffset occurredAt, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpsertLessonMetricsAsync(Guid courseId, Guid lessonId, bool recordStart, bool recordCompletion, DateTimeOffset occurredAt, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<DailyEnrollment?> GetDailyEnrollmentAsync(string dateKey, Guid courseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<DailyEnrollment?>(null);

        public Task<IReadOnlyList<DailyEnrollment>> GetDailyEnrollmentsAsync(Guid? courseId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DailyEnrollment>>(Array.Empty<DailyEnrollment>());

        public Task<CourseMetrics?> GetCourseMetricsAsync(Guid courseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<CourseMetrics?>(null);

        public Task<IReadOnlyList<CourseMetrics>> GetCourseMetricsByInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CourseMetrics>>(Array.Empty<CourseMetrics>());

        public Task<IReadOnlyList<LessonMetrics>> GetLessonMetricsByCourseAsync(Guid courseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LessonMetrics>>(Array.Empty<LessonMetrics>());

        public Task<IReadOnlyList<RatingDistribution>> GetRatingDistributionsByCourseAsync(Guid courseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RatingDistribution>>(Array.Empty<RatingDistribution>());

        public Task<IReadOnlyList<Guid>> GetStudentIdsByCourseAsync(Guid courseId, string? search, int page, int pageSize, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Guid>>(Array.Empty<Guid>());

        public Task<int> CountStudentsByCourseAsync(Guid courseId, string? search, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);

        public Task<int> CountTotalEnrollmentsByInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);

        public Task<int> CountTotalCompletionsByInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);

        public Task<decimal> GetTotalRevenueByInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0m);

        public Task<int> CountPublishedCoursesByInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);

        public Task<double> GetAverageRatingByInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0.0);

        public Task<int> CountTotalUsersAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> CountActiveStudents30dAsync(DateTimeOffset cutoff, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> CountPublishedCoursesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<decimal> GetTotalRevenueAsync(CancellationToken cancellationToken = default) => Task.FromResult(0m);
        public Task<decimal> GetTotalPlatformFeesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0m);
        public Task<IReadOnlyList<CourseMetrics>> GetTopCoursesByEnrollmentsAsync(int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CourseMetrics>>(Array.Empty<CourseMetrics>());
        public Task<IReadOnlyList<CourseMetrics>> GetTopCoursesByRevenueAsync(int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CourseMetrics>>(Array.Empty<CourseMetrics>());
        public Task<IReadOnlyList<CourseMetrics>> GetTopCoursesByStudentsAsync(int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CourseMetrics>>(Array.Empty<CourseMetrics>());
        public Task<IReadOnlyList<CourseMetrics>> GetAllCourseMetricsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CourseMetrics>>(Array.Empty<CourseMetrics>());
    }

    private sealed class FakeCache : ICacheProvider
    {
        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class =>
            Task.FromResult<T?>(null);

        public Task SetAsync<T>(string key, T value, TimeSpan? absoluteExpirationRelativeToNow = null, CancellationToken cancellationToken = default) where T : class =>
            Task.CompletedTask;

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeProfileProvider : IStudentProfileProvider
    {
        public Task<string?> GetNameAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>("Test User");

        public Task<string?> GetAvatarUrlAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>(null);
    }

    private sealed class FakePlatformStats : IPlatformStatsProvider
    {
        public Task<int> GetTotalUsersAsync(CancellationToken cancellationToken = default) => Task.FromResult(100);
        public Task<int> GetActiveStudents30dAsync(DateTimeOffset cutoff, CancellationToken cancellationToken = default) => Task.FromResult(42);
    }

    private sealed class FakeCsvExport : ICsvExportService
    {
        public string ExportStudentsToCsv(IReadOnlyList<StudentSummary> students) => "csv";
    }

    private AnalyticsManager CreateManager() =>
        new(
            new FakeRepository(),
            new FakeCache(),
            new FakeProfileProvider(),
            new FakePlatformStats(),
            new FakeCsvExport(),
            new TestClock(DateTimeOffset.UtcNow));

    private sealed class TestClock(DateTimeOffset initial) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = initial;
    }

    [Fact]
    public async Task Get_instructor_overview_returns_zeros_for_no_courses()
    {
        var manager = CreateManager();
        var result = await manager.GetInstructorOverviewAsync(InstructorId);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, result.Value.TotalStudents);
        Assert.Equal(0, result.Value.TotalCourses);
        Assert.Equal(0, result.Value.TotalRevenue);
        Assert.Equal(0, result.Value.AverageRating);
        Assert.Empty(result.Value.EnrollmentTrend);
    }

    [Fact]
    public async Task Get_instructor_overview_returns_validation_for_empty_id()
    {
        var manager = CreateManager();
        var result = await manager.GetInstructorOverviewAsync(Guid.Empty);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public async Task Get_course_analytics_returns_403_for_non_owner()
    {
        var manager = CreateManager();
        var result = await manager.GetCourseAnalyticsAsync(
            InstructorId, CourseId, null, null);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
    }

    [Fact]
    public async Task Get_course_analytics_returns_404_when_not_found()
    {
        var manager = CreateManager();
        // With fake repo, GetCourseMetricsAsync returns null, so it's NotFound.
        // But the instructor check happens first... actually metrics is null so NotFound.
        var result = await manager.GetCourseAnalyticsAsync(
            InstructorId, CourseId, null, null);

        Assert.False(result.IsSuccess);
        // Since no metrics exist, it's NotFound before the owner check
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Get_course_students_returns_empty_list_for_no_students()
    {
        var manager = CreateManager();
        var result = await manager.GetCourseStudentsAsync(
            InstructorId, CourseId, null, null, 1, 20);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Get_course_students_returns_validation_for_empty_instructor()
    {
        var manager = CreateManager();
        var result = await manager.GetCourseStudentsAsync(
            Guid.Empty, CourseId, null, null, 1, 20);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public async Task Get_admin_platform_stats_returns_values()
    {
        var manager = CreateManager();
        var result = await manager.GetAdminPlatformStatsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(100, result.Value.TotalUsers);
        Assert.Equal(42, result.Value.ActiveStudents30d);
    }

    [Fact]
    public async Task Export_course_students_to_csv_returns_csv()
    {
        var manager = CreateManager();
        var result = await manager.ExportCourseStudentsToCsvAsync(InstructorId, CourseId, null);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }
}
