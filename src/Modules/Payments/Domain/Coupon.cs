using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Payments.Domain;

/// <summary>
/// A discount coupon. Validation logic (expiry, active, usage) is enforced
/// here; the caller supplies the clock so behavior is deterministic in tests.
/// </summary>
public sealed class Coupon : Entity<Guid>
{
    public const int MaxCodeLength = 50;
    public const int MaxReasonLength = 200;

    // EF Core constructor
    private Coupon() : base(Guid.Empty)
    {
        Code = string.Empty;
    }

    private Coupon(
        Guid id,
        string code,
        CouponType type,
        decimal value,
        DateTimeOffset? expiresAt,
        int maxUses,
        int usedCount,
        bool isActive,
        DateTimeOffset createdAt)
        : base(id)
    {
        Code = code;
        Type = type;
        Value = value;
        ExpiresAt = expiresAt;
        MaxUses = maxUses;
        UsedCount = usedCount;
        IsActive = isActive;
        CreatedAt = createdAt;
    }

    public string Code { get; private set; }
    public CouponType Type { get; private set; }
    public decimal Value { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public int MaxUses { get; private set; }
    public int UsedCount { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsUsable(IClock clock)
    {
        if (!IsActive)
        {
            return false;
        }
        if (ExpiresAt.HasValue && clock.UtcNow >= ExpiresAt.Value)
        {
            return false;
        }
        if (MaxUses > 0 && UsedCount >= MaxUses)
        {
            return false;
        }
        return true;
    }

    public decimal DiscountFor(decimal amount)
    {
        if (amount <= 0m)
        {
            return 0m;
        }

        return Type switch
        {
            CouponType.Percent => Math.Round(amount * Value / 100m, 2, MidpointRounding.AwayFromZero),
            CouponType.Fixed => Math.Min(Value, amount),
            _ => 0m
        };
    }

    public static Result<Coupon> Create(
        Guid id,
        string code,
        CouponType type,
        decimal value,
        DateTimeOffset? expiresAt = null,
        int maxUses = 0,
        bool isActive = true,
        IClock? clock = null)
    {
        clock ??= new SystemClock();

        if (id == Guid.Empty)
        {
            return Fail<Coupon>("coupon_id_required", "A coupon id is required.", ErrorType.Validation);
        }
        if (string.IsNullOrWhiteSpace(code) || code.Length > MaxCodeLength)
        {
            return Fail<Coupon>("code_invalid", "A coupon code of 50 characters or fewer is required.", ErrorType.Validation);
        }
        if (value < 0m)
        {
            return Fail<Coupon>("value_invalid", "The coupon value must be zero or greater.", ErrorType.Validation);
        }
        if (type == CouponType.Percent && value > 100m)
        {
            return Fail<Coupon>("percent_invalid", "A percentage coupon cannot exceed 100%.", ErrorType.Validation);
        }
        if (expiresAt.HasValue && expiresAt.Value <= clock.UtcNow)
        {
            return Fail<Coupon>("coupon_expired", "The coupon is already expired.", ErrorType.Validation);
        }
        if (maxUses < 0)
        {
            return Fail<Coupon>("max_uses_invalid", "Max uses must be zero or greater.", ErrorType.Validation);
        }

        return Result<Coupon>.Success(new Coupon(
            id,
            code.Trim().ToUpperInvariant(),
            type,
            value,
            expiresAt,
            maxUses,
            usedCount: 0,
            isActive,
            clock.UtcNow));
    }

    public Result MarkUsed()
    {
        if (!IsActive)
        {
            return Fail("coupon_inactive", "The coupon is not active.", ErrorType.Conflict);
        }
        if (ExpiresAt.HasValue && DateTimeOffset.UtcNow >= ExpiresAt.Value)
        {
            return Fail("coupon_expired", "The coupon has expired.", ErrorType.Conflict);
        }
        if (MaxUses > 0 && UsedCount >= MaxUses)
        {
            return Fail("coupon_uses_exhausted", "The coupon usage limit has been reached.", ErrorType.Conflict);
        }

        UsedCount++;
        return Result.Success();
    }

    private static Result<T> Fail<T>(string code, string description, ErrorType type) =>
        Result<T>.Failure(new Error(code, description, type));

    private static Result Fail(string code, string description, ErrorType type) =>
        Result.Failure(new Error(code, description, type));
}
