using Lms.Modules.Notifications.Domain;
using Lms.Modules.Notifications.Services;
using Lms.SharedKernel.Events;
using MediatR;

namespace Lms.Modules.Notifications.Handlers;

/// <summary>
/// Sends a welcome email when a new account is registered. Transactional.
/// </summary>
public sealed class UserRegisteredHandler(
    NotificationsManager notifications) : INotificationHandler<UserRegistered>
{
    public async Task Handle(UserRegistered notification, CancellationToken cancellationToken)
    {
        await notifications.CreateAndSendEmailAsync(
            notification.UserId,
            notification.Email,
            NotificationType.Welcome,
            "Welcome to LMS",
            $"Hello {notification.FullName}, welcome to the Learning Management System!",
            "welcome",
            $"{{\"user_id\": \"{notification.UserId}\", \"requested_role\": \"{notification.RequestedRole}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends an instructor approval email. Transactional.
/// </summary>
public sealed class InstructorApprovedHandler(
    NotificationsManager notifications) : INotificationHandler<InstructorApproved>
{
    public async Task Handle(InstructorApproved notification, CancellationToken cancellationToken)
    {
        await notifications.CreateAndSendEmailAsync(
            notification.UserId,
            notification.Email,
            NotificationType.InstructorApproved,
            "Instructor application approved",
            $"Hello {notification.FullName}, your instructor application has been approved!",
            "instructor_approved",
            $"{{\"application_id\": \"{notification.ApplicationId}\", \"user_id\": \"{notification.UserId}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends an enrollment confirmation email. Promotional.
/// </summary>
public sealed class CourseEnrolledHandler(
    NotificationsManager notifications) : INotificationHandler<CourseEnrolled>
{
    public async Task Handle(CourseEnrolled notification, CancellationToken cancellationToken)
    {
        await notifications.CreateAndSendEmailAsync(
            notification.UserId,
            string.Empty,
            NotificationType.CourseEnrolled,
            "Welcome to the course!",
            "You have successfully enrolled in a new course. Start learning today!",
            "course_enrolled",
            $"{{\"enrollment_id\": \"{notification.EnrollmentId}\", \"course_id\": \"{notification.CourseId}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends a new course published announcement. Promotional.
/// </summary>
public sealed class CoursePublishedHandler(
    NotificationsManager notifications) : INotificationHandler<CoursePublished>
{
    public async Task Handle(CoursePublished notification, CancellationToken cancellationToken)
    {
        await notifications.CreateInAppNotificationAsync(
            notification.InstructorId,
            NotificationType.CoursePublished,
            "Course published",
            $"Your course \"{notification.Title}\" is now published.",
            $"{{\"course_id\": \"{notification.CourseId}\", \"slug\": \"{notification.Slug}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends a payment receipt email. Transactional.
/// </summary>
public sealed class PaymentSucceededHandler(
    NotificationsManager notifications) : INotificationHandler<PaymentSucceeded>
{
    public async Task Handle(PaymentSucceeded notification, CancellationToken cancellationToken)
    {
        await notifications.CreateAndSendEmailAsync(
            notification.UserId,
            string.Empty,
            NotificationType.PaymentSucceeded,
            "Payment receipt",
            $"Your payment of {notification.Amount} {notification.Currency} was successful.",
            "payment_receipt",
            $"{{\"payment_id\": \"{notification.PaymentId}\", \"course_id\": \"{notification.CourseId}\", \"amount\": {notification.Amount}, \"currency\": \"{notification.Currency}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends a payment failure email. Transactional.
/// </summary>
public sealed class PaymentFailedHandler(
    NotificationsManager notifications) : INotificationHandler<PaymentFailed>
{
    public async Task Handle(PaymentFailed notification, CancellationToken cancellationToken)
    {
        await notifications.CreateAndSendEmailAsync(
            notification.UserId,
            string.Empty,
            NotificationType.PaymentFailed,
            "Payment problem",
            $"Your payment of {notification.Amount} {notification.Currency} failed. Reason: {notification.Reason ?? "unknown"}.",
            "payment_failed",
            $"{{\"payment_id\": \"{notification.PaymentId}\", \"course_id\": \"{notification.CourseId}\", \"reason\": \"{notification.Reason}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends a subscription past-due email. Transactional.
/// </summary>
public sealed class SubscriptionPastDueHandler(
    NotificationsManager notifications) : INotificationHandler<SubscriptionPastDue>
{
    public async Task Handle(SubscriptionPastDue notification, CancellationToken cancellationToken)
    {
        await notifications.CreateAndSendEmailAsync(
            notification.UserId,
            string.Empty,
            NotificationType.SubscriptionPastDue,
            "Subscription past due",
            $"Your subscription payment is past due. Please update your payment method by {notification.CurrentPeriodEnd:yyyy-MM-dd}.",
            "subscription_past_due",
            $"{{\"subscription_id\": \"{notification.SubscriptionId}\", \"plan_id\": \"{notification.PlanId}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends a quiz result summary email. Promotional.
/// </summary>
public sealed class QuizSubmittedHandler(
    NotificationsManager notifications) : INotificationHandler<QuizSubmitted>
{
    public async Task Handle(QuizSubmitted notification, CancellationToken cancellationToken)
    {
        var passed = notification.Score >= notification.MaxScore * 0.6m;
        await notifications.CreateAndSendEmailAsync(
            notification.UserId,
            string.Empty,
            NotificationType.QuizSubmitted,
            "Quiz results",
            $"Your quiz result: {notification.Score}/{notification.MaxScore} ({(notification.Score / (decimal)notification.MaxScore * 100):F0}%). {(passed ? "Congratulations, you passed!" : "Keep studying and try again.")}",
            "quiz_results",
            $"{{\"submission_id\": \"{notification.SubmissionId}\", \"course_id\": \"{notification.CourseId}\", \"score\": {notification.Score}, \"max_score\": {notification.MaxScore}}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends a certificate download email. Transactional.
/// </summary>
public sealed class CertificateIssuedHandler(
    NotificationsManager notifications) : INotificationHandler<CertificateIssued>
{
    public async Task Handle(CertificateIssued notification, CancellationToken cancellationToken)
    {
        await notifications.CreateAndSendEmailAsync(
            notification.UserId,
            string.Empty,
            NotificationType.CertificateIssued,
            "Your certificate is ready",
            $"Your certificate is ready to download. Verification code: {notification.VerificationCode}",
            "certificate_issued",
            $"{{\"certificate_id\": \"{notification.CertificateId}\", \"course_id\": \"{notification.CourseId}\", \"verification_code\": \"{notification.VerificationCode}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends a video processed email to the instructor. Promotional.
/// </summary>
public sealed class VideoProcessedHandler(
    NotificationsManager notifications) : INotificationHandler<VideoProcessed>
{
    public async Task Handle(VideoProcessed notification, CancellationToken cancellationToken)
    {
        await notifications.CreateInAppNotificationAsync(
            notification.InstructorId,
            NotificationType.VideoProcessed,
            "Video processed",
            $"Your video \"{notification.Title}\" has been processed and is ready for students.",
            $"{{\"video_id\": \"{notification.VideoId}\", \"lesson_id\": \"{notification.LessonId}\", \"course_id\": \"{notification.CourseId}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Sends a video processing failed email to the instructor. Transactional.
/// </summary>
public sealed class VideoProcessingFailedHandler(
    NotificationsManager notifications) : INotificationHandler<VideoProcessingFailed>
{
    public async Task Handle(VideoProcessingFailed notification, CancellationToken cancellationToken)
    {
        await notifications.CreateAndSendEmailAsync(
            notification.InstructorId,
            string.Empty,
            NotificationType.VideoProcessingFailed,
            "Video processing failed",
            $"Your video \"{notification.Title}\" failed to process. Error: {notification.Error ?? "unknown"}.",
            "video_processing_failed",
            $"{{\"video_id\": \"{notification.VideoId}\", \"lesson_id\": \"{notification.LessonId}\", \"course_id\": \"{notification.CourseId}\", \"error\": \"{notification.Error}\"}}",
            cancellationToken);
    }
}

/// <summary>
/// Creates an in-app notification when a lesson is completed. Promotional.
/// </summary>
public sealed class LessonCompletedHandler(
    NotificationsManager notifications) : INotificationHandler<LessonCompleted>
{
    public async Task Handle(LessonCompleted notification, CancellationToken cancellationToken)
    {
        await notifications.CreateInAppNotificationAsync(
            notification.UserId,
            NotificationType.LessonCompleted,
            "Lesson completed",
            $"You completed a lesson ({notification.CourseProgressPercent:F0}% course progress).",
            $"{{\"lesson_id\": \"{notification.LessonId}\", \"course_id\": \"{notification.CourseId}\", \"progress_percent\": {notification.CourseProgressPercent}}}",
            cancellationToken);
    }
}

/// <summary>
/// Creates an in-app notification when a course is completed. Transactional.
/// </summary>
public sealed class CourseCompletedHandler(
    NotificationsManager notifications) : INotificationHandler<CourseCompleted>
{
    public async Task Handle(CourseCompleted notification, CancellationToken cancellationToken)
    {
        await notifications.CreateInAppNotificationAsync(
            notification.UserId,
            NotificationType.CourseCompleted,
            "Course completed!",
            $"Congratulations! You completed the course ({notification.ProgressPercent:F0}%).",
            $"{{\"course_id\": \"{notification.CourseId}\", \"progress_percent\": {notification.ProgressPercent}}}",
            cancellationToken);
    }
}
