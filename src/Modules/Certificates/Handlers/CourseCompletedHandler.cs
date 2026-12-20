using Lms.Modules.Certificates.Services;
using Lms.SharedKernel.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Certificates.Handlers;

/// <summary>
/// Issues a certificate when a learner completes a course. Issuance is idempotent
/// and safe to retry; repeated completions return the existing certificate. Failures
/// are logged without failing the underlying course-completion event.
/// </summary>
public sealed class CourseCompletedHandler(
    CertificatesManager certificates,
    ILogger<CourseCompletedHandler> logger) : INotificationHandler<CourseCompleted>
{
    public async Task Handle(CourseCompleted notification, CancellationToken cancellationToken)
    {
        try
        {
            var result = await certificates.IssueForCourseCompletedAsync(notification, cancellationToken);
            if (!result.IsSuccess)
            {
                logger.LogWarning(
                    "Certificate issuance failed for user {UserId} and course {CourseId}: {Error}",
                    notification.UserId,
                    notification.CourseId,
                    result.Error);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Certificate issuance failed for user {UserId} and course {CourseId}.",
                notification.UserId,
                notification.CourseId);
        }
    }
}