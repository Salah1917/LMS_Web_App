using Lms.Modules.Analytics.Data;
using Lms.Modules.Analytics.Domain;
using Lms.SharedKernel.Events;
using MediatR;

namespace Lms.Modules.Analytics.Handlers;

/// <summary>
/// Projects <see cref="CourseEnrolled"/> into daily enrollment and course
/// metric read models.
/// </summary>
public sealed class CourseEnrolledHandler(
    IAnalyticsRepository repository) : INotificationHandler<CourseEnrolled>
{
    public async Task Handle(CourseEnrolled notification, CancellationToken cancellationToken)
    {
        // Idempotent: an enrollment is projected once per enrollment id.
        if (await repository.EnrollmentProjectedAsync(notification.EnrollmentId, cancellationToken))
        {
            return;
        }

        var dateKey = notification.OccurredAt.ToString("yyyy-MM-dd");
        await repository.AddDailyEnrollmentAsync(
            notification.EnrollmentId,
            dateKey,
            notification.CourseId,
            1,
            notification.OccurredAt,
            cancellationToken);

        // Project the student-course enrollment (idempotent by user+course).
        if (!await repository.StudentEnrollmentProjectedAsync(notification.UserId, notification.CourseId, cancellationToken))
        {
            await repository.AddStudentEnrollmentAsync(
                notification.EnrollmentId,
                notification.UserId,
                notification.CourseId,
                notification.OccurredAt,
                cancellationToken);
        }

        await repository.UpsertCourseMetricsAsync(
            notification.CourseId,
            instructorId: Guid.Empty,
            currency: "USD",
            recordEnrollment: true,
            recordCompletion: false,
            revenue: null,
            refund: null,
            occurredAt: notification.OccurredAt,
            cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// Projects <see cref="LessonCompleted"/> into lesson metrics and course
/// completion count.
/// </summary>
public sealed class LessonCompletedHandler(
    IAnalyticsRepository repository) : INotificationHandler<LessonCompleted>
{
    public async Task Handle(LessonCompleted notification, CancellationToken cancellationToken)
    {
        await repository.UpsertLessonMetricsAsync(
            notification.CourseId,
            notification.LessonId,
            recordStart: false,
            recordCompletion: true,
            occurredAt: notification.OccurredAt,
            cancellationToken);

        await repository.UpsertCourseMetricsAsync(
            notification.CourseId,
            instructorId: Guid.Empty,
            currency: "USD",
            recordEnrollment: false,
            recordCompletion: true,
            revenue: null,
            refund: null,
            occurredAt: notification.OccurredAt,
            cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// Projects <see cref="CourseCompleted"/> into course completion count.
/// </summary>
public sealed class CourseCompletedHandler(
    IAnalyticsRepository repository) : INotificationHandler<CourseCompleted>
{
    public async Task Handle(CourseCompleted notification, CancellationToken cancellationToken)
    {
        await repository.UpsertCourseMetricsAsync(
            notification.CourseId,
            instructorId: Guid.Empty,
            currency: "USD",
            recordEnrollment: false,
            recordCompletion: true,
            revenue: null,
            refund: null,
            occurredAt: notification.OccurredAt,
            cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// Projects <see cref="PaymentSucceeded"/> into course revenue.
/// </summary>
public sealed class PaymentSucceededHandler(
    IAnalyticsRepository repository) : INotificationHandler<PaymentSucceeded>
{
    public async Task Handle(PaymentSucceeded notification, CancellationToken cancellationToken)
    {
        await repository.UpsertCourseMetricsAsync(
            notification.CourseId,
            instructorId: Guid.Empty,
            currency: notification.Currency,
            recordEnrollment: false,
            recordCompletion: false,
            revenue: notification.Amount,
            refund: null,
            occurredAt: notification.OccurredAt,
            cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// Projects <see cref="PaymentRefunded"/> into course refunds.
/// </summary>
public sealed class PaymentRefundedHandler(
    IAnalyticsRepository repository) : INotificationHandler<PaymentRefunded>
{
    public async Task Handle(PaymentRefunded notification, CancellationToken cancellationToken)
    {
        await repository.UpsertCourseMetricsAsync(
            notification.CourseId,
            instructorId: Guid.Empty,
            currency: notification.Currency,
            recordEnrollment: false,
            recordCompletion: false,
            revenue: null,
            refund: notification.Amount,
            occurredAt: notification.OccurredAt,
            cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// Projects <see cref="CoursePublished"/> into course metrics, resolving the
/// instructor id for the course.
/// </summary>
public sealed class CoursePublishedHandler(
    IAnalyticsRepository repository) : INotificationHandler<CoursePublished>
{
    public async Task Handle(CoursePublished notification, CancellationToken cancellationToken)
    {
        await repository.UpsertCourseMetricsAsync(
            notification.CourseId,
            instructorId: notification.InstructorId,
            currency: "USD",
            recordEnrollment: false,
            recordCompletion: false,
            revenue: null,
            refund: null,
            occurredAt: notification.OccurredAt,
            cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);
    }
}
