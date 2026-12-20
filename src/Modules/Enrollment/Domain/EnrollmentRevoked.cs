using Lms.SharedKernel.Domain;
using MediatR;

namespace Lms.Modules.Enrollment.Domain;

/// <summary>Published when access is revoked, for example after a refund.</summary>
public sealed class EnrollmentRevoked : DomainEvent, INotification
{
    public Guid EnrollmentId { get; }
    public Guid UserId { get; }
    public Guid CourseId { get; }
    public string Reason { get; }

    public EnrollmentRevoked(
        Guid enrollmentId,
        Guid userId,
        Guid courseId,
        string reason,
        DateTimeOffset occurredAt)
        : base(occurredAt)
    {
        EnrollmentId = enrollmentId;
        UserId = userId;
        CourseId = courseId;
        Reason = reason;
    }
}
