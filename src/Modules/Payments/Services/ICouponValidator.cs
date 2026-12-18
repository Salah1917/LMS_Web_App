namespace Lms.Modules.Payments.Services;

/// <summary>Coupon validation seam backed by the Payments coupon store.</summary>
public interface ICouponValidator
{
    Task<CouponResult> ValidateAsync(
        string? code,
        decimal amount,
        CancellationToken cancellationToken = default);
}

/// <summary>Outcome of coupon validation.</summary>
public sealed record CouponResult(
    bool IsValid,
    decimal Discount,
    string? ErrorCode,
    string? ErrorMessage);
