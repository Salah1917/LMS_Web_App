using Lms.Modules.Analytics.Domain;

namespace Lms.Analytics.Tests.Unit;

public sealed class AnalyticsDomainTests
{
    [Fact]
    public void Daily_enrollment_create_sets_properties()
    {
        var now = DateTimeOffset.UtcNow;
        var enrollment = DailyEnrollment.Create("2026-12-18", Guid.NewGuid(), 3, now);

        Assert.Equal("2026-12-18", enrollment.DateKey);
        Assert.Equal(3, enrollment.EnrollmentCount);
        Assert.Equal(now, enrollment.OccurredAt);
        Assert.NotEqual(Guid.Empty, enrollment.Id);
    }

    [Fact]
    public void Daily_enrollment_add_enrollments_increases_count()
    {
        var enrollment = DailyEnrollment.Create("2026-12-18", Guid.NewGuid(), 1, DateTimeOffset.UtcNow);
        enrollment.AddEnrollments(2, DateTimeOffset.UtcNow.AddHours(1));

        Assert.Equal(3, enrollment.EnrollmentCount);
    }

    [Fact]
    public void Daily_enrollment_create_rejects_empty_date_key()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            DailyEnrollment.Create(string.Empty, Guid.NewGuid(), 1, DateTimeOffset.UtcNow));
        Assert.Contains("Date key is required", ex.Message);
    }

    [Fact]
    public void Course_metrics_create_sets_properties()
    {
        var now = DateTimeOffset.UtcNow;
        var metrics = CourseMetrics.Create(Guid.NewGuid(), Guid.NewGuid(), "USD", now);

        Assert.Equal(0, metrics.TotalEnrollments);
        Assert.Equal(0, metrics.TotalCompletions);
        Assert.Equal(0, metrics.TotalRevenue);
        Assert.Equal("USD", metrics.Currency);
        Assert.Equal(now, metrics.UpdatedAt);
        Assert.Equal(0m, metrics.NetRevenue);
        Assert.Equal(0, metrics.CompletionRate);
    }

    [Fact]
    public void Course_metrics_record_enrollment_increases_count()
    {
        var metrics = CourseMetrics.Create(Guid.NewGuid(), Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);
        metrics.RecordEnrollment(DateTimeOffset.UtcNow);

        Assert.Equal(1, metrics.TotalEnrollments);
    }

    [Fact]
    public void Course_metrics_record_completion_increases_count()
    {
        var metrics = CourseMetrics.Create(Guid.NewGuid(), Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);
        metrics.RecordCompletion(DateTimeOffset.UtcNow);

        Assert.Equal(1, metrics.TotalCompletions);
    }

    [Fact]
    public void Course_metrics_record_revenue_adds_to_total()
    {
        var metrics = CourseMetrics.Create(Guid.NewGuid(), Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);
        metrics.RecordRevenue(99.99m, DateTimeOffset.UtcNow);

        Assert.Equal(99.99m, metrics.TotalRevenue);
        Assert.Equal(99.99m, metrics.NetRevenue);
    }

    [Fact]
    public void Course_metrics_record_refund_adds_to_refunds()
    {
        var metrics = CourseMetrics.Create(Guid.NewGuid(), Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);
        metrics.RecordRevenue(100m, DateTimeOffset.UtcNow);
        metrics.RecordRefund(20m, DateTimeOffset.UtcNow);

        Assert.Equal(20m, metrics.TotalRefunds);
        Assert.Equal(80m, metrics.NetRevenue);
    }

    [Fact]
    public void Course_metrics_completion_rate_is_zero_when_no_enrollments()
    {
        var metrics = CourseMetrics.Create(Guid.NewGuid(), Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);
        Assert.Equal(0, metrics.CompletionRate);
    }

    [Fact]
    public void Course_metrics_completion_rate_is_percentage()
    {
        var metrics = CourseMetrics.Create(Guid.NewGuid(), Guid.NewGuid(), "USD", DateTimeOffset.UtcNow);
        metrics.RecordEnrollment(DateTimeOffset.UtcNow);
        metrics.RecordEnrollment(DateTimeOffset.UtcNow);
        metrics.RecordCompletion(DateTimeOffset.UtcNow);

        Assert.Equal(50, metrics.CompletionRate);
    }

    [Fact]
    public void Course_metrics_create_rejects_empty_course_id()
    {
        Assert.Throws<ArgumentException>(() =>
            CourseMetrics.Create(Guid.Empty, Guid.NewGuid(), "USD", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Course_metrics_create_allows_unresolved_instructor_id()
    {
        var metrics = CourseMetrics.Create(Guid.NewGuid(), Guid.Empty, "USD", DateTimeOffset.UtcNow);
        Assert.Equal(Guid.Empty, metrics.InstructorId);
    }

    [Fact]
    public void Lesson_metrics_create_sets_properties()
    {
        var now = DateTimeOffset.UtcNow;
        var lesson = LessonMetrics.Create(Guid.NewGuid(), Guid.NewGuid(), now);

        Assert.Equal(0, lesson.StartedCount);
        Assert.Equal(0, lesson.CompletedCount);
        Assert.Equal(now, lesson.UpdatedAt);
        Assert.Equal(0, lesson.DropOffRate);
    }

    [Fact]
    public void Lesson_metrics_record_start_and_completion()
    {
        var lesson = LessonMetrics.Create(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        lesson.RecordStart(DateTimeOffset.UtcNow);
        lesson.RecordStart(DateTimeOffset.UtcNow);
        lesson.RecordCompletion(DateTimeOffset.UtcNow);

        Assert.Equal(2, lesson.StartedCount);
        Assert.Equal(1, lesson.CompletedCount);
        Assert.Equal(50, lesson.DropOffRate);
    }

    [Fact]
    public void Rating_distribution_increment_increases_count()
    {
        var rating = RatingDistribution.Create(Guid.NewGuid(), 5, DateTimeOffset.UtcNow);
        rating.Increment(DateTimeOffset.UtcNow);
        rating.Increment(DateTimeOffset.UtcNow);

        Assert.Equal(5, rating.Rating);
        Assert.Equal(2, rating.Count);
    }

    [Fact]
    public void Student_enrollment_create_sets_properties()
    {
        var now = DateTimeOffset.UtcNow;
        var enrollment = StudentEnrollment.Create(Guid.NewGuid(), Guid.NewGuid(), now);

        Assert.Equal(now, enrollment.EnrolledAt);
        Assert.NotEqual(Guid.Empty, enrollment.Id);
    }
}
