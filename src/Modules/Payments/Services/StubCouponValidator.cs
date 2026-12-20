using System.Collections.Concurrent;

namespace Lms.Modules.Payments.Services;

/// <summary>
/// Deterministic coupon validator used until a persistent coupon store is wired.
/// </summary>
public sealed class StubCouponValidator : ICouponValidator
{
    private readonly ConcurrentDictionary<string, CouponResult> _coupons = new(StringComparer.OrdinalIgnoreCase);

    public int ValidateCallCount { get; private set; }

    public void Set(string code, CouponResult result) => _coupons[code.Trim().ToUpperInvariant()] = result;

    public void Remove(string code) => _coupons.TryRemove(code.Trim().ToUpperInvariant(), out _);

    public Task<CouponResult> ValidateAsync(
        string? code,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateCallCount++;

        if (string.IsNullOrWhiteSpace(code))
        {
            return Task.FromResult(new CouponResult(false, 0m, null, null));
        }

        _coupons.TryGetValue(code.Trim().ToUpperInvariant(), out var result);
        return Task.FromResult(result ?? new CouponResult(false, 0m, "coupon_not_found", "The coupon code was not found."));
    }
}
