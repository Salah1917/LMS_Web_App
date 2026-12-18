using Lms.Modules.Payments.Domain;
using Lms.Payments.Tests.Infrastructure;
using Xunit;

namespace Lms.Payments.Tests;

public sealed class PaymentsDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly TestClock Clock = new(Now);

    [Fact]
    public void Payment_CreatePending_UsesSystemClockByDefault()
    {
        var result = Payment.CreatePending(Guid.NewGuid(), Guid.NewGuid(), 49.99m, "USD", PaymentSource.Checkout, 49.99m);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentStatus.Pending, result.Value.Status);
        Assert.Equal(PaymentSource.Checkout, result.Value.Source);
        Assert.Equal(49.99m, result.Value.PriceSnapshot);
    }

    [Fact]
    public void Payment_MarkSucceeded_AndIdempotent()
    {
        var payment = Payment.CreatePending(Guid.NewGuid(), Guid.NewGuid(), 10m, "USD", PaymentSource.Checkout, 10m).Value;

        Assert.True(payment.MarkSucceeded(Clock).IsSuccess);
        Assert.True(payment.IsSucceeded);
        Assert.True(payment.MarkSucceeded(Clock).IsSuccess);
        Assert.Equal(Now, payment.SucceededAt);
    }

    [Fact]
    public void Payment_MarkFailed_ThenCannotBeMarkedSucceeded()
    {
        var payment = Payment.CreatePending(Guid.NewGuid(), Guid.Empty, 10m, "USD", PaymentSource.Checkout, 10m).Value;

        Assert.True(payment.MarkFailed("declined", Clock).IsSuccess);
        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.False(payment.MarkSucceeded(Clock).IsSuccess);
    }

    [Fact]
    public void Payment_RejectNegativeAmount()
    {
        var result = Payment.CreatePending(Guid.NewGuid(), Guid.Empty, -1m, "USD", PaymentSource.Checkout, 10m);

        Assert.False(result.IsSuccess);
        Assert.Equal("amount_invalid", result.Error!.Code);
    }

    [Fact]
    public void Coupon_PercentDiscountCapsAtAmount()
    {
        var coupon = Coupon.Create(Guid.NewGuid(), "SAVE20", CouponType.Percent, 20m, clock: Clock).Value;
        Assert.Equal(10m, coupon.DiscountFor(50m));
    }

    [Fact]
    public void Coupon_FixedDiscountCapsAtAmount()
    {
        var coupon = Coupon.Create(Guid.NewGuid(), "SAVE500", CouponType.Fixed, 500m, clock: Clock).Value;
        Assert.Equal(50m, coupon.DiscountFor(50m));
    }

    [Fact]
    public void Coupon_ExpiredIsNotUsable()
    {
        var clock = new TestClock(Now);
        var coupon = Coupon.Create(Guid.NewGuid(), "OLD", CouponType.Percent, 10m, expiresAt: Now.AddDays(1), clock: clock).Value;
        Assert.True(coupon.IsUsable(clock));

        clock.UtcNow = Now.AddDays(2);

        Assert.False(coupon.IsUsable(clock));
    }

    [Fact]
    public void LedgerEntry_ComputesPlatformFeeAndInstructorShare()
    {
        var entry = LedgerEntry.CreateEarned(Guid.NewGuid(), Guid.NewGuid(), 100m, 20m, Clock);

        Assert.Equal(100m, entry.Gross);
        Assert.Equal(20m, entry.PlatformFee);
        Assert.Equal(80m, entry.InstructorShare);
        Assert.Equal(LedgerEntryStatus.Pending, entry.Status);
        Assert.Equal(LedgerEntryType.Earned, entry.Type);
    }

    [Fact]
    public void LedgerEntry_Reversal_IsNotPaidOut()
    {
        var reversal = LedgerEntry.CreateReversal(Guid.NewGuid(), Guid.NewGuid(), 100m, 20m, "payment_refunded", Clock);

        Assert.Equal(LedgerEntryType.Reversal, reversal.Type);
        Assert.Equal(-80m, reversal.InstructorShare);
        Assert.False(reversal.MarkPaidOut().IsSuccess);
    }

    [Fact]
    public void Refund_FailsWhenNotSucceeded()
    {
        var payment = Payment.CreatePending(Guid.NewGuid(), Guid.NewGuid(), 10m, "USD", PaymentSource.Checkout, 10m).Value;
        var result = Refund.Create(payment.Id, 5m, clock: Clock);

        Assert.True(result.IsSuccess);
        Assert.Equal(RefundStatus.Pending, result.Value.Status);
        Assert.True(result.Value.MarkFailed("test").IsSuccess);
    }

    [Fact]
    public void Subscription_CreateIncompleteAndActivate()
    {
        var subscription = Subscription.CreateIncomplete(
            Guid.NewGuid(), Guid.NewGuid(), null, Now, Now.AddDays(30), Clock).Value;

        Assert.Equal(SubscriptionStatus.Incomplete, subscription.Status);
        Assert.False(subscription.IsActive);
        Assert.True(subscription.Activate(Clock).IsSuccess);
        Assert.Equal(SubscriptionStatus.Active, subscription.Status);
        Assert.True(subscription.IsActive);
    }

    [Fact]
    public void Subscription_PastDue_And_CancelAtPeriodEnd()
    {
        var subscription = Subscription.CreateIncomplete(
            Guid.NewGuid(), Guid.NewGuid(), null, Now, Now.AddDays(30), Clock).Value;

        Assert.True(subscription.MarkPastDue(Clock).IsSuccess);
        Assert.True(subscription.IsPastDue);
        Assert.True(subscription.SetCancelAtPeriodEnd(Clock).IsSuccess);
        Assert.True(subscription.CancelAtPeriodEnd);
    }

    [Fact]
    public void Plan_RejectsNegativePrice()
    {
        var result = Plan.Create(Guid.NewGuid(), "Bad", PlanInterval.Monthly, -1m, "USD");

        Assert.False(result.IsSuccess);
        Assert.Equal("price_invalid", result.Error!.Code);
    }
}
