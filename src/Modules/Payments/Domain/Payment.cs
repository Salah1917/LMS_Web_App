using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Payments.Domain;

/// <summary>
/// Aggregate root for a payment. Tracks the lifecycle from pending through
/// success/failure/refund and records a price snapshot so coupons or price
/// changes can never be forged from the client.
/// </summary>
public sealed class Payment : AggregateRoot<Guid>
{
    public const int MaxPaymentIntentIdLength = 200;
    public const int MaxCouponCodeLength = 50;
    public const int MaxFailureReasonLength = 500;

    // EF Core constructor
    private Payment() : base(Guid.Empty)
    {
        Currency = string.Empty;
    }

    private Payment(
        Guid id,
        Guid userId,
        Guid? courseId,
        decimal amount,
        string currency,
        PaymentSource source,
        string? paymentIntentId,
        decimal priceSnapshot,
        string? couponCode,
        decimal couponDiscount,
        DateTimeOffset createdAt)
        : base(id)
    {
        UserId = userId;
        CourseId = courseId;
        Amount = amount;
        Currency = currency;
        Status = PaymentStatus.Pending;
        Source = source;
        PaymentIntentId = paymentIntentId;
        PriceSnapshot = priceSnapshot;
        CouponCode = couponCode;
        CouponDiscount = couponDiscount;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public Guid? CourseId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    public PaymentStatus Status { get; private set; }
    public PaymentSource Source { get; private set; }
    public string? PaymentIntentId { get; private set; }
    public decimal PriceSnapshot { get; private set; }
    public string? CouponCode { get; private set; }
    public decimal CouponDiscount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SucceededAt { get; private set; }
    public DateTimeOffset? FailedAt { get; private set; }
    public string? FailureReason { get; private set; }

    public bool IsSucceeded => Status == PaymentStatus.Succeeded;
    public bool IsTerminal => Status is PaymentStatus.Succeeded or PaymentStatus.Failed or PaymentStatus.Refunded;

    public static Result<Payment> CreatePending(
        Guid userId,
        Guid? courseId,
        decimal amount,
        string currency,
        PaymentSource source,
        decimal priceSnapshot,
        string? couponCode = null,
        decimal couponDiscount = 0m,
        IClock? clock = null)
    {
        clock ??= new SystemClock();

        if (userId == Guid.Empty)
        {
            return Fail<Payment>("user_id_required", "A user id is required.", ErrorType.Validation);
        }
        if (amount < 0m)
        {
            return Fail<Payment>("amount_invalid", "The amount must be zero or greater.", ErrorType.Validation);
        }
        if (string.IsNullOrWhiteSpace(currency))
        {
            return Fail<Payment>("currency_required", "A currency is required.", ErrorType.Validation);
        }
        if (!string.IsNullOrWhiteSpace(couponCode) && couponCode.Length > MaxCouponCodeLength)
        {
            return Fail<Payment>("coupon_code_too_long", "The coupon code is too long.", ErrorType.Validation);
        }

        return Result<Payment>.Success(new Payment(
            Guid.NewGuid(),
            userId,
            courseId,
            amount,
            currency,
            source,
            paymentIntentId: null,
            priceSnapshot,
            string.IsNullOrWhiteSpace(couponCode) ? null : couponCode.Trim(),
            couponDiscount,
            clock.UtcNow));
    }

    public Result SetPaymentIntentId(string paymentIntentId)
    {
        if (IsTerminal)
        {
            return Fail("payment_terminal", "A terminal payment cannot be updated.", ErrorType.Conflict);
        }
        if (string.IsNullOrWhiteSpace(paymentIntentId))
        {
            return Fail("payment_intent_id_required", "A payment intent id is required.", ErrorType.Validation);
        }
        if (paymentIntentId.Length > MaxPaymentIntentIdLength)
        {
            return Fail("payment_intent_id_too_long", "The payment intent id is too long.", ErrorType.Validation);
        }

        PaymentIntentId = paymentIntentId.Trim();
        return Result.Success();
    }

    public Result MarkSucceeded(IClock clock)
    {
        if (Status == PaymentStatus.Succeeded)
        {
            return Result.Success();
        }
        if (IsTerminal)
        {
            return Fail("payment_terminal", "A terminal payment cannot be marked succeeded.", ErrorType.Conflict);
        }

        Status = PaymentStatus.Succeeded;
        SucceededAt = clock.UtcNow;
        return Result.Success();
    }

    public Result MarkFailed(string reason, IClock clock)
    {
        if (Status == PaymentStatus.Failed)
        {
            return Result.Success();
        }
        if (IsTerminal)
        {
            return Fail("payment_terminal", "A terminal payment cannot be marked failed.", ErrorType.Conflict);
        }

        Status = PaymentStatus.Failed;
        FailedAt = clock.UtcNow;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "payment_failed" : reason.Trim();
        if (FailureReason.Length > MaxFailureReasonLength)
        {
            FailureReason = FailureReason[..MaxFailureReasonLength];
        }

        return Result.Success();
    }

    public Result MarkRefunded()
    {
        if (Status != PaymentStatus.Succeeded)
        {
            return Fail("payment_not_succeeded", "Only a succeeded payment can be refunded.", ErrorType.Conflict);
        }

        Status = PaymentStatus.Refunded;
        return Result.Success();
    }

    public Result MarkPartiallyRefunded()
    {
        if (Status != PaymentStatus.Succeeded)
        {
            return Fail("payment_not_succeeded", "Only a succeeded payment can be partially refunded.", ErrorType.Conflict);
        }

        Status = PaymentStatus.PartiallyRefunded;
        return Result.Success();
    }

    private static Result<T> Fail<T>(string code, string description, ErrorType type) =>
        Result<T>.Failure(new Error(code, description, type));

    private static Result Fail(string code, string description, ErrorType type) =>
        Result.Failure(new Error(code, description, type));
}
