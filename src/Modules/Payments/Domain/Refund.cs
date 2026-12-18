using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Payments.Domain;

/// <summary>
/// Audit entity for a refund against a payment. Append-only: once created it is
/// never mutated or deleted; reversals are new rows.
/// </summary>
public sealed class Refund : Entity<Guid>
{
    public const int MaxReasonLength = 500;
    public const int MaxProviderRefundIdLength = 200;

    // EF Core constructor
    private Refund() : base(Guid.Empty) { }

    private Refund(
        Guid id,
        Guid paymentId,
        decimal amount,
        string? reason,
        string? providerRefundId,
        RefundStatus status,
        DateTimeOffset createdAt)
        : base(id)
    {
        PaymentId = paymentId;
        Amount = amount;
        Reason = reason;
        ProviderRefundId = providerRefundId;
        Status = status;
        CreatedAt = createdAt;
    }

    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public string? Reason { get; private set; }
    public string? ProviderRefundId { get; private set; }
    public RefundStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<Refund> Create(
        Guid paymentId,
        decimal amount,
        string? reason = null,
        string? providerRefundId = null,
        RefundStatus status = RefundStatus.Pending,
        IClock? clock = null)
    {
        clock ??= new SystemClock();

        if (paymentId == Guid.Empty)
        {
            return Fail<Refund>("payment_id_required", "A payment id is required.", ErrorType.Validation);
        }
        if (amount <= 0m)
        {
            return Fail<Refund>("amount_invalid", "The refund amount must be greater than zero.", ErrorType.Validation);
        }
        if (!string.IsNullOrWhiteSpace(reason) && reason.Length > MaxReasonLength)
        {
            return Fail<Refund>("reason_too_long", "The reason is too long.", ErrorType.Validation);
        }
        if (!string.IsNullOrWhiteSpace(providerRefundId) && providerRefundId.Length > MaxProviderRefundIdLength)
        {
            return Fail<Refund>("provider_refund_id_too_long", "The provider refund id is too long.", ErrorType.Validation);
        }

        return Result<Refund>.Success(new Refund(
            Guid.NewGuid(),
            paymentId,
            amount,
            string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            string.IsNullOrWhiteSpace(providerRefundId) ? null : providerRefundId.Trim(),
            status,
            clock.UtcNow));
    }

    public Result MarkSucceeded(string? providerRefundId = null)
    {
        if (Status == RefundStatus.Succeeded)
        {
            return Result.Success();
        }
        if (Status == RefundStatus.Failed)
        {
            return Fail("refund_failed", "A failed refund cannot be marked succeeded.", ErrorType.Conflict);
        }

        Status = RefundStatus.Succeeded;
        ProviderRefundId = string.IsNullOrWhiteSpace(providerRefundId)
            ? ProviderRefundId
            : providerRefundId.Trim();
        return Result.Success();
    }

    public Result MarkFailed(string? reason = null)
    {
        if (Status == RefundStatus.Failed)
        {
            return Result.Success();
        }
        if (Status == RefundStatus.Succeeded)
        {
            return Fail("refund_succeeded", "A succeeded refund cannot be marked failed.", ErrorType.Conflict);
        }

        Status = RefundStatus.Failed;
        Reason = string.IsNullOrWhiteSpace(reason) ? Reason : reason.Trim();
        return Result.Success();
    }

    private static Result<T> Fail<T>(string code, string description, ErrorType type) =>
        Result<T>.Failure(new Error(code, description, type));

    private static Result Fail(string code, string description, ErrorType type) =>
        Result.Failure(new Error(code, description, type));
}
