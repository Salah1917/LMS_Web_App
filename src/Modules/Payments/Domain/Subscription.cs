using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Payments.Domain;

/// <summary>
/// Aggregate root for a user's subscription. Activation and cancellation are
/// driven by webhooks (source of truth), never by client claims.
/// </summary>
public sealed class Subscription : AggregateRoot<Guid>
{
    public const int MaxStripeSubscriptionIdLength = 200;

    // EF Core constructor
    private Subscription() : base(Guid.Empty) { }

    private Subscription(
        Guid id,
        Guid userId,
        Guid planId,
        SubscriptionStatus status,
        string? stripeSubscriptionId,
        DateTimeOffset currentPeriodStart,
        DateTimeOffset currentPeriodEnd,
        bool cancelAtPeriodEnd,
        DateTimeOffset? canceledAt,
        DateTimeOffset createdAt)
        : base(id)
    {
        UserId = userId;
        PlanId = planId;
        Status = status;
        StripeSubscriptionId = stripeSubscriptionId;
        CurrentPeriodStart = currentPeriodStart;
        CurrentPeriodEnd = currentPeriodEnd;
        CancelAtPeriodEnd = cancelAtPeriodEnd;
        CanceledAt = canceledAt;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public Guid PlanId { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public string? StripeSubscriptionId { get; private set; }
    public DateTimeOffset CurrentPeriodStart { get; private set; }
    public DateTimeOffset CurrentPeriodEnd { get; private set; }
    public bool CancelAtPeriodEnd { get; private set; }
    public DateTimeOffset? CanceledAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsActive => Status == SubscriptionStatus.Active;
    public bool IsPastDue => Status == SubscriptionStatus.PastDue;
    public bool IsCanceled => Status == SubscriptionStatus.Canceled;

    public static Result<Subscription> CreateIncomplete(
        Guid userId,
        Guid planId,
        string? stripeSubscriptionId,
        DateTimeOffset currentPeriodStart,
        DateTimeOffset currentPeriodEnd,
        IClock? clock = null)
    {
        clock ??= new SystemClock();

        if (userId == Guid.Empty)
        {
            return Fail<Subscription>("user_id_required", "A user id is required.", ErrorType.Validation);
        }
        if (planId == Guid.Empty)
        {
            return Fail<Subscription>("plan_id_required", "A plan id is required.", ErrorType.Validation);
        }
        if (currentPeriodEnd <= currentPeriodStart)
        {
            return Fail<Subscription>("period_invalid", "The period end must be after the period start.", ErrorType.Validation);
        }

        return Result<Subscription>.Success(new Subscription(
            Guid.NewGuid(),
            userId,
            planId,
            SubscriptionStatus.Incomplete,
            stripeSubscriptionId,
            currentPeriodStart,
            currentPeriodEnd,
            cancelAtPeriodEnd: false,
            canceledAt: null,
            clock.UtcNow));
    }

    public Result Activate(IClock? clock = null)
    {
        clock ??= new SystemClock();

        if (Status == SubscriptionStatus.Active)
        {
            return Result.Success();
        }

        Status = SubscriptionStatus.Active;
        CanceledAt = null;
        return Result.Success();
    }

    public Result MarkPastDue(IClock? clock = null)
    {
        clock ??= new SystemClock();

        if (Status == SubscriptionStatus.PastDue)
        {
            return Result.Success();
        }

        Status = SubscriptionStatus.PastDue;
        return Result.Success();
    }

    public Result SetCancelAtPeriodEnd(IClock? clock = null)
    {
        clock ??= new SystemClock();

        if (Status == SubscriptionStatus.Canceled)
        {
            return Result.Success();
        }

        CancelAtPeriodEnd = true;
        return Result.Success();
    }

    public Result MarkCanceled(IClock? clock = null)
    {
        clock ??= new SystemClock();

        if (Status == SubscriptionStatus.Canceled)
        {
            return Result.Success();
        }

        Status = SubscriptionStatus.Canceled;
        CanceledAt = clock.UtcNow;
        return Result.Success();
    }

    public Result SetStripeSubscriptionId(string stripeSubscriptionId)
    {
        if (string.IsNullOrWhiteSpace(stripeSubscriptionId))
        {
            return Fail("stripe_subscription_id_required", "A stripe subscription id is required.", ErrorType.Validation);
        }
        if (stripeSubscriptionId.Length > MaxStripeSubscriptionIdLength)
        {
            return Fail("stripe_subscription_id_too_long", "The stripe subscription id is too long.", ErrorType.Validation);
        }

        StripeSubscriptionId = stripeSubscriptionId.Trim();
        return Result.Success();
    }

    public Result AdvancePeriod(DateTimeOffset newPeriodStart, DateTimeOffset newPeriodEnd)
    {
        if (newPeriodEnd <= newPeriodStart)
        {
            return Fail("period_invalid", "The period end must be after the period start.", ErrorType.Validation);
        }

        CurrentPeriodStart = newPeriodStart;
        CurrentPeriodEnd = newPeriodEnd;
        return Result.Success();
    }

    private static Result<T> Fail<T>(string code, string description, ErrorType type) =>
        Result<T>.Failure(new Error(code, description, type));

    private static Result Fail(string code, string description, ErrorType type) =>
        Result.Failure(new Error(code, description, type));
}
