using Lms.Modules.Analytics.Data;
using Lms.Modules.Analytics.Domain;
using Lms.SharedKernel.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Analytics.Handlers;

/// <summary>
/// Projects <see cref="CourseEnrolled"/> into daily enrollment and course
/// metric read models.
/// </summary>
public sealed class CourseEnrolledHandler(
    IAnalyticsRepository repository,
    ILogger<CourseEnrolledHandler> logger) : INotificationHandler<CourseEnrolled>
{
    public async Task Handle(CourseEnrolled notification, CancellationToken cancellationToken)
    {
        // Idempotent: an enrollment is projected once per enrollment id.
        if (await repository.EnrollmentProjectedAsync(notification.EnrollmentId, cancellationToken))
        {
            logger.LogDebug("CourseEnrolled {EnrollmentId} already projected for course {CourseId}, skipping", notification.EnrollmentId, notification.CourseId);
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

        logger.LogInformation("Projected CourseEnrolled for course {CourseId}, user {UserId}, enrollment {EnrollmentId}", notification.CourseId, notification.UserId, notification.EnrollmentId);
    }
}

/// <summary>
/// Projects <see cref="LessonCompleted"/> into lesson metrics and course
/// completion count.
/// </summary>
public sealed class LessonCompletedHandler(
    IAnalyticsRepository repository,
    ILogger<LessonCompletedHandler> logger) : INotificationHandler<LessonCompleted>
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

        logger.LogInformation("Projected LessonCompleted for course {CourseId}, lesson {LessonId}, user {UserId}", notification.CourseId, notification.LessonId, notification.UserId);
    }
}

/// <summary>
/// Projects <see cref="CourseCompleted"/> into course completion count.
/// </summary>
public sealed class CourseCompletedHandler(
    IAnalyticsRepository repository,
    ILogger<CourseCompletedHandler> logger) : INotificationHandler<CourseCompleted>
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

        logger.LogInformation("Projected CourseCompleted for course {CourseId}, user {UserId}", notification.CourseId, notification.UserId);
    }
}

/// <summary>
/// Projects <see cref="PaymentSucceeded"/> into course revenue.
/// </summary>
public sealed class PaymentSucceededHandler(
    IAnalyticsRepository repository,
    ILogger<PaymentSucceededHandler> logger) : INotificationHandler<PaymentSucceeded>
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

        logger.LogInformation("Projected PaymentSucceeded for course {CourseId}, amount {Amount} {Currency}", notification.CourseId, notification.Amount, notification.Currency);
    }
}

/// <summary>
/// Projects <see cref="PaymentRefunded"/> into course refunds.
/// </summary>
public sealed class PaymentRefundedHandler(
    IAnalyticsRepository repository,
    ILogger<PaymentRefundedHandler> logger) : INotificationHandler<PaymentRefunded>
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

        logger.LogInformation("Projected PaymentRefunded for course {CourseId}, amount {Amount} {Currency}", notification.CourseId, notification.Amount, notification.Currency);
    }
}

/// <summary>
/// Projects <see cref="CoursePublished"/> into course metrics, resolving the
/// instructor id for the course.
/// </summary>
public sealed class CoursePublishedHandler(
    IAnalyticsRepository repository,
    ILogger<CoursePublishedHandler> logger) : INotificationHandler<CoursePublished>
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

        logger.LogInformation("Projected CoursePublished for course {CourseId}, instructor {InstructorId}", notification.CourseId, notification.InstructorId);
    }
}
