namespace Lms.Modules.Enrollment.Services;

/// <summary>Inputs for a refund request sent through the payment abstraction.</summary>
public sealed record RefundRequestInput(
    Guid PaymentId,
    Guid EnrollmentId,
    Guid UserId,
    Guid CourseId,
    decimal Amount,
    string Currency,
    string? Reason);

/// <summary>Outcome returned by the payment abstraction.</summary>
public sealed record RefundOutcome(
    bool Success,
    string? RefundId,
    string? ErrorCode,
    string? ErrorMessage);

/// <summary>
/// Clean seam over Payments. Enrollment publishes <c>PaymentRefunded</c> after a
/// successful call, so the event pipeline is identical once Payments is wired.
/// </summary>
public interface IPaymentRefunder
{
    Task<RefundOutcome> RefundAsync(RefundRequestInput request, CancellationToken cancellationToken = default);
}
