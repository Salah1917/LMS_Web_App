using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Enrollment.Domain;

/// <summary>Audit record for a refund attempt against the payment abstraction.</summary>
public sealed class RefundRequest : Entity<Guid>
{
    public const int MaxReasonLength = 500;

    // EF Core constructor
    private RefundRequest() : base(Guid.Empty) { }

    private RefundRequest(
        Guid id,
        Guid enrollmentId,
        Guid userId,
        Guid courseId,
        string? paymentId,
        string? reason,
        RefundRequestStatus status,
        string? refundId,
        DateTimeOffset requestedAt)
        : base(id)
    {
        EnrollmentId = enrollmentId;
        UserId = userId;
        CourseId = courseId;
        PaymentId = paymentId;
        Reason = reason;
        Status = status;
        RefundId = refundId;
        RequestedAt = requestedAt;
    }

    public Guid EnrollmentId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CourseId { get; private set; }
    public string? PaymentId { get; private set; }
    public string? Reason { get; private set; }
    public RefundRequestStatus Status { get; private set; }
    public string? RefundId { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }

    public static RefundRequest Create(
        Guid enrollmentId,
        Guid userId,
        Guid courseId,
        string? paymentId,
        string? reason,
        string? refundId,
        RefundRequestStatus status,
        IClock clock)
    {
        var normalizedReason = string.IsNullOrWhiteSpace(reason)
            ? null
            : reason.Trim().Length > MaxReasonLength ? reason.Trim()[..MaxReasonLength] : reason.Trim();

        return new RefundRequest(
            Guid.NewGuid(),
            enrollmentId,
            userId,
            courseId,
            paymentId,
            normalizedReason,
            status,
            refundId,
            clock.UtcNow);
    }
}
