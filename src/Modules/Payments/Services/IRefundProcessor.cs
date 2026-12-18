namespace Lms.Modules.Payments.Services;

/// <summary>
/// Public refund seam. Enrollment integrates through this seam (via the host
/// adapter) without referencing the Payments module directly.
/// </summary>
public interface IRefundProcessor
{
    Task<RefundOutcome> RefundAsync(
        RefundInput input,
        CancellationToken cancellationToken = default);
}
