using Lms.Modules.Analytics.Domain;
using Lms.Modules.Analytics.Data;
using Lms.SharedKernel.Events;

namespace Lms.Analytics.Tests.Integration;

public sealed class AnalyticsProjectionTests : AnalyticsTestBase
{
    protected override AnalyticsApiFactory Factory { get; } = new();

    private static readonly Guid EnrollmentId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid UserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid CourseId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid LessonId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task Course_enrolled_projects_daily_enrollment_and_student_enrollment()
    {
        await Factory.PublishAsync(new CourseEnrolled(
            EnrollmentId, UserId, CourseId, Factory.Clock.UtcNow));

        var metrics = await Factory.FindCourseMetricsAsync(CourseId);
        Assert.NotNull(metrics);
        Assert.Equal(1, metrics!.TotalEnrollments);

        var enrollments = await Factory.GetDailyEnrollmentsAsync(
            CourseId, Factory.Clock.UtcNow.Date, Factory.Clock.UtcNow.Date);
        Assert.Single(enrollments);
        Assert.Equal(1, enrollments[0].EnrollmentCount);
    }

    [Fact]
    public async Task Course_enrolled_is_idempotent()
    {
        await Factory.PublishAsync(new CourseEnrolled(
            EnrollmentId, UserId, CourseId, Factory.Clock.UtcNow));
        await Factory.PublishAsync(new CourseEnrolled(
            EnrollmentId, UserId, CourseId, Factory.Clock.UtcNow));

        var enrollments = await Factory.GetDailyEnrollmentsAsync(
            CourseId, Factory.Clock.UtcNow.Date, Factory.Clock.UtcNow.Date);
        // Idempotent: same enrollment id projects once
        Assert.Single(enrollments);
        Assert.Equal(1, enrollments[0].EnrollmentCount);
    }

    [Fact]
    public async Task Lesson_completed_projects_lesson_metrics()
    {
        await Factory.PublishAsync(new LessonCompleted(
            UserId, CourseId, LessonId, 50, Factory.Clock.UtcNow));

        var metrics = await Factory.FindCourseMetricsAsync(CourseId);
        Assert.NotNull(metrics);
        Assert.Equal(1, metrics!.TotalCompletions);
    }

    [Fact]
    public async Task Course_completed_projects_completion()
    {
        await Factory.PublishAsync(new CourseCompleted(
            UserId, CourseId, 100, Factory.Clock.UtcNow));

        var metrics = await Factory.FindCourseMetricsAsync(CourseId);
        Assert.NotNull(metrics);
        Assert.Equal(1, metrics!.TotalCompletions);
    }

    [Fact]
    public async Task Payment_succeeded_projects_revenue()
    {
        await Factory.PublishAsync(new PaymentSucceeded(
            Guid.NewGuid(), UserId, CourseId, 99.99m, "USD", Factory.Clock.UtcNow));

        var metrics = await Factory.FindCourseMetricsAsync(CourseId);
        Assert.NotNull(metrics);
        Assert.Equal(99.99m, metrics!.TotalRevenue);
        Assert.Equal(99.99m, metrics.NetRevenue);
    }

    [Fact]
    public async Task Payment_refunded_projects_refund()
    {
        await Factory.PublishAsync(new PaymentSucceeded(
            Guid.NewGuid(), UserId, CourseId, 100m, "USD", Factory.Clock.UtcNow));
        await Factory.PublishAsync(new PaymentRefunded(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), UserId, CourseId, 20m, "USD", Factory.Clock.UtcNow));

        var metrics = await Factory.FindCourseMetricsAsync(CourseId);
        Assert.NotNull(metrics);
        Assert.Equal(20m, metrics!.TotalRefunds);
        Assert.Equal(80m, metrics.NetRevenue);
    }

    [Fact]
    public async Task Course_published_sets_instructor_id()
    {
        await Factory.PublishAsync(new CourseEnrolled(
            EnrollmentId, UserId, CourseId, Factory.Clock.UtcNow));
        await Factory.PublishAsync(new CoursePublished(
            CourseId, InstructorId, "Test Course", "test-course", Factory.Clock.UtcNow));

        var metrics = await Factory.FindCourseMetricsAsync(CourseId);
        Assert.NotNull(metrics);
        Assert.Equal(InstructorId, metrics!.InstructorId);
    }

    private static readonly Guid InstructorId = Guid.Parse("11111111-1111-1111-1111-111111111111");
}
