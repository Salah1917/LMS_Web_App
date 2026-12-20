using Lms.Modules.Payments.Contracts;
using Lms.Modules.Payments.Data;
using Lms.Modules.Payments.Domain;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Payments.Services;

/// <summary>
/// Application facade implementing <see cref="IPaymentsApi"/>. Cross-module facts
/// (course pricing) are reached only through the seams in this module, never
/// through direct references to other modules.
/// </summary>
public sealed class PaymentsManager(
    IPaymentRepository repository,
    ICourseCatalog courses,
    IPaymentGateway gateway,
    ICouponValidator coupons,
    IEnrollmentChecker enrollmentChecker,
    IPublisher publisher,
    IClock clock,
    IOptions<PaymentsOptions> options,
    ILogger<PaymentsManager> logger) : IPaymentsApi
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private readonly ILogger<PaymentsManager> _logger = logger;

    // ==================== Checkout ====================

    public async Task<Result<CheckoutResponse>> CheckoutAsync(
        Guid userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Checkout started for user {UserId} course {CourseId}", userId, request.CourseId);

        var course = await courses.GetAsync(request.CourseId, cancellationToken);
        if (course is null || !course.IsPublished)
        {
            return Fail<CheckoutResponse>("course_not_available", "The course is not available for checkout.", ErrorType.NotFound);
        }

        var alreadyEnrolled = await enrollmentChecker.IsEnrolledAsync(userId, course.CourseId, cancellationToken);
        if (alreadyEnrolled)
        {
            return Fail<CheckoutResponse>("already_enrolled", "You are already enrolled in this course.", ErrorType.Conflict);
        }

        decimal discount = 0m;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var coupon = await coupons.ValidateAsync(request.CouponCode, course.Price, cancellationToken);
            if (!coupon.IsValid)
            {
                return Fail<CheckoutResponse>(coupon.ErrorCode ?? "coupon_invalid", coupon.ErrorMessage ?? "The coupon is invalid or expired.", ErrorType.Validation);
            }
            discount = coupon.Discount;
        }

        var amount = Math.Max(course.Price - discount, 0m);
        var source = amount == 0m ? PaymentSource.Coupon : PaymentSource.Checkout;

        var created = Payment.CreatePending(
            userId,
            course.CourseId,
            amount,
            course.Currency,
            source,
            course.Price,
            request.CouponCode,
            discount);
        if (!created.IsSuccess)
        {
            return Fail<CheckoutResponse>(created.Error!);
        }

        var payment = created.Value;

        if (source == PaymentSource.Coupon)
        {
            var mark = payment.MarkSucceeded(clock);
            if (!mark.IsSuccess)
            {
                return Fail<CheckoutResponse>(mark.Error!);
            }
            await repository.AddAsync(payment, cancellationToken);
            await CreateLedgerEntryAsync(payment, cancellationToken);
            await PublishPaymentSucceeded(payment, cancellationToken);

            _logger.LogInformation("Payment {PaymentId} completed via coupon for user {UserId}", payment.Id, userId);

            return Result<CheckoutResponse>.Success(new CheckoutResponse(
                null,
                null,
                "coupon",
                amount,
                course.Currency));
        }

        _logger.LogInformation("Payment {PaymentId} created for user {UserId} amount {Amount}", payment.Id, userId, amount);

        var intent = await gateway.CreatePaymentIntentAsync(
            payment.Id,
            amount,
            course.Currency,
            $"course_{course.CourseId}",
            cancellationToken);

        if (!intent.Success)
        {
            var failed = payment.MarkFailed(intent.ErrorCode ?? "payment_intent_failed", clock);
            if (!failed.IsSuccess)
            {
                return Fail<CheckoutResponse>(failed.Error!);
            }
            await repository.AddAsync(payment, cancellationToken);
            await PublishPaymentFailed(payment, intent.ErrorMessage ?? "Payment intent creation failed.", cancellationToken);
            return Fail<CheckoutResponse>("payment_intent_failed", intent.ErrorMessage ?? "Unable to create payment intent.", ErrorType.Failure);
        }

        var setIntent = payment.SetPaymentIntentId(intent.PaymentIntentId!);
        if (!setIntent.IsSuccess)
        {
            return Fail<CheckoutResponse>(setIntent.Error!);
        }
        await repository.AddAsync(payment, cancellationToken);

        return Result<CheckoutResponse>.Success(new CheckoutResponse(
            intent.PaymentIntentId,
            intent.ClientSecret,
            "purchase",
            amount,
            course.Currency));
    }

    // ==================== Webhook ====================

    public async Task<Result<WebhookResult>> ProcessWebhookAsync(
        string eventId,
        string type,
        byte[] payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(eventId))
        {
            return Fail<WebhookResult>("event_id_required", "A webhook event id is required.", ErrorType.Validation);
        }

        var existing = await repository.WebhookEventExistsAsync(eventId, cancellationToken);
        if (existing)
        {
            return Result<WebhookResult>.Success(new WebhookResult(eventId, true, true));
        }

        string? paymentIntentId = null;
        string? subscriptionId = null;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(payload);
            if (doc.RootElement.TryGetProperty("payment_intent_id", out var pi))
            {
                paymentIntentId = pi.GetString();
            }
            if (doc.RootElement.TryGetProperty("subscription_id", out var si))
            {
                subscriptionId = si.GetString();
            }
        }
        catch
        {
            // Payload may not be JSON; continue with ids from the envelope if provided.
        }

        await repository.MarkWebhookEventProcessedAsync(eventId, type, cancellationToken);

        switch (type)
        {
            case "payment_intent.succeeded":
                await HandlePaymentSucceeded(paymentIntentId, cancellationToken);
                break;
            case "payment_intent.payment_failed":
                await HandlePaymentFailed(paymentIntentId, type, cancellationToken);
                break;
            case "invoice.paid":
                await HandleSubscriptionActivated(subscriptionId, cancellationToken);
                break;
            case "invoice.payment_failed":
                await HandleSubscriptionPastDue(subscriptionId, cancellationToken);
                break;
            case "customer.subscription.deleted":
                await HandleSubscriptionCanceled(subscriptionId, cancellationToken);
                break;
        }

        return Result<WebhookResult>.Success(new WebhookResult(eventId, true, false));
    }

    // ==================== Subscriptions ====================

    public async Task<Result<IReadOnlyList<PlanResponse>>> GetPlansAsync(CancellationToken cancellationToken = default)
    {
        var plans = await repository.GetActivePlansAsync(cancellationToken);
        var result = plans.Select(p => new PlanResponse(
            p.Id,
            p.Name,
            p.Interval.ToString(),
            p.Price,
            p.Currency,
            p.Features)).ToList();
        return Result<IReadOnlyList<PlanResponse>>.Success(result);
    }

    public async Task<Result<SubscriptionResponse>> SubscribeAsync(
        Guid userId,
        SubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var existing = await repository.FindActiveSubscriptionByUserAsync(userId, cancellationToken);
        if (existing is not null)
        {
            return Fail<SubscriptionResponse>("duplicate_subscription", "You already have an active subscription.", ErrorType.Conflict);
        }

        var plan = await repository.FindPlanAsync(request.PlanId, cancellationToken);
        if (plan is null || !plan.IsActive)
        {
            return Fail<SubscriptionResponse>("plan_not_found", "The plan was not found or is not active.", ErrorType.NotFound);
        }

        var created = Subscription.CreateIncomplete(
            userId,
            plan.Id,
            stripeSubscriptionId: null,
            clock.UtcNow,
            clock.UtcNow.Add(plan.Interval == PlanInterval.Monthly ? TimeSpan.FromDays(30) : TimeSpan.FromDays(365)));
        if (!created.IsSuccess)
        {
            return Fail<SubscriptionResponse>(created.Error!);
        }

        var subscription = created.Value;
        var gatewayResult = await gateway.CreateSubscriptionAsync(
            subscription.Id,
            plan.Id,
            plan.Price,
            plan.Currency,
            cancellationToken);

        if (!gatewayResult.Success)
        {
            return Fail<SubscriptionResponse>(gatewayResult.ErrorCode ?? "subscription_creation_failed", gatewayResult.ErrorMessage ?? "Unable to create subscription.", ErrorType.Failure);
        }

        var setStripeId = subscription.SetStripeSubscriptionId(gatewayResult.StripeSubscriptionId!);
        if (!setStripeId.IsSuccess)
        {
            return Fail<SubscriptionResponse>(setStripeId.Error!);
        }
        await repository.AddAsync(subscription, cancellationToken);

        return Result<SubscriptionResponse>.Success(new SubscriptionResponse(gatewayResult.ClientSecret, "incomplete"));
    }

    public async Task<Result<CurrentSubscriptionResponse?>> GetMySubscriptionAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var subscription = await repository.FindLatestSubscriptionByUserAsync(userId, cancellationToken);
        if (subscription is null)
        {
            return Result<CurrentSubscriptionResponse?>.Success(null);
        }

        return Result<CurrentSubscriptionResponse?>.Success(new CurrentSubscriptionResponse(
            subscription.Id,
            subscription.PlanId,
            subscription.Status.ToString(),
            subscription.CurrentPeriodEnd,
            subscription.CancelAtPeriodEnd));
    }

    public async Task<Result> CancelMySubscriptionAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var subscription = await repository.FindLatestSubscriptionByUserAsync(userId, cancellationToken);
        if (subscription is null)
        {
            return Fail("subscription_not_found", "No subscription was found.", ErrorType.NotFound);
        }
        if (subscription.IsCanceled)
        {
            return Result.Success();
        }

        var canceled = subscription.SetCancelAtPeriodEnd(clock);
        if (!canceled.IsSuccess)
        {
            return Fail(canceled.Error!);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    // ==================== Earnings ====================

    public async Task<Result<EarningsSummaryResponse>> GetEarningsAsync(
        Guid instructorId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var entries = await repository.GetLedgerEntriesAsync(instructorId, from, to, cancellationToken);
        var totalGross = entries.Sum(e => e.Gross);
        var totalEarned = entries.Sum(e => e.InstructorShare);
        var pending = entries.Where(e => e.Status == LedgerEntryStatus.Pending).Sum(e => e.InstructorShare);
        var paidOut = entries.Where(e => e.Status == LedgerEntryStatus.PaidOut).Sum(e => e.InstructorShare);

        return Result<EarningsSummaryResponse>.Success(new EarningsSummaryResponse(totalGross, totalEarned, pending, paidOut));
    }

    public async Task<Result<PagedResult<LedgerTransactionResponse>>> GetLedgerTransactionsAsync(
        Guid instructorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var entries = await repository.GetLedgerEntriesAsync(instructorId, null, null, cancellationToken);
        var totalCount = entries.Count;
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = entries
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new LedgerTransactionResponse(
                e.Id,
                e.PaymentId,
                e.Type.ToString(),
                e.Gross,
                e.PlatformFeePercent,
                e.PlatformFee,
                e.InstructorShare,
                e.Status.ToString(),
                e.Reason,
                e.CreatedAt))
            .ToList();

        return Result<PagedResult<LedgerTransactionResponse>>.Success(
            new PagedResult<LedgerTransactionResponse>(items, page, pageSize, totalCount, totalPages));
    }

    // ==================== Helpers ====================

    private async Task CreateLedgerEntryAsync(Payment payment, CancellationToken cancellationToken)
    {
        if (payment.CourseId is not { } courseId)
        {
            return;
        }

        var instructorId = await GetInstructorIdAsync(courseId, cancellationToken);
        if (instructorId is null)
        {
            return;
        }

        var entry = LedgerEntry.CreateEarned(
            instructorId.Value,
            payment.Id,
            payment.Amount,
            options.Value.PlatformFeePercent,
            clock);
        await repository.AddAsync(entry, cancellationToken);
    }

    private async Task<Guid?> GetInstructorIdAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await courses.GetAsync(courseId, cancellationToken);
        return course?.InstructorId == Guid.Empty ? null : course?.InstructorId;
    }

    private async Task HandlePaymentSucceeded(string? paymentIntentId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(paymentIntentId))
        {
            return;
        }

        var payment = await repository.FindByPaymentIntentIdAsync(paymentIntentId, cancellationToken);
        if (payment is null || payment.IsSucceeded)
        {
            return;
        }

        var mark = payment.MarkSucceeded(clock);
        if (!mark.IsSuccess)
        {
            return;
        }

        await repository.SaveChangesAsync(cancellationToken);
        await CreateLedgerEntryAsync(payment, cancellationToken);
        await PublishPaymentSucceeded(payment, cancellationToken);
    }

    private async Task HandlePaymentFailed(string? paymentIntentId, string type, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(paymentIntentId))
        {
            return;
        }

        var payment = await repository.FindByPaymentIntentIdAsync(paymentIntentId, cancellationToken);
        if (payment is null || payment.IsTerminal)
        {
            return;
        }

        var mark = payment.MarkFailed(type, clock);
        if (!mark.IsSuccess)
        {
            return;
        }

        await repository.SaveChangesAsync(cancellationToken);
        await PublishPaymentFailed(payment, "Payment failed.", cancellationToken);
    }

    private async Task HandleSubscriptionActivated(string? subscriptionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(subscriptionId))
        {
            return;
        }

        var subscription = await repository.FindByStripeSubscriptionIdAsync(subscriptionId, cancellationToken);
        if (subscription is null)
        {
            return;
        }

        var activated = subscription.Activate(clock);
        if (!activated.IsSuccess)
        {
            return;
        }

        await repository.SaveChangesAsync(cancellationToken);
    }

    private async Task HandleSubscriptionPastDue(string? subscriptionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(subscriptionId))
        {
            return;
        }

        var subscription = await repository.FindByStripeSubscriptionIdAsync(subscriptionId, cancellationToken);
        if (subscription is null)
        {
            return;
        }

        var marked = subscription.MarkPastDue(clock);
        if (!marked.IsSuccess)
        {
            return;
        }

        await repository.SaveChangesAsync(cancellationToken);
        await publisher.Publish(new SubscriptionPastDue(
            subscription.Id,
            subscription.UserId,
            subscription.PlanId,
            subscription.CurrentPeriodEnd,
            clock.UtcNow), cancellationToken);
    }

    private async Task HandleSubscriptionCanceled(string? subscriptionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(subscriptionId))
        {
            return;
        }

        var subscription = await repository.FindByStripeSubscriptionIdAsync(subscriptionId, cancellationToken);
        if (subscription is null)
        {
            return;
        }

        var canceled = subscription.MarkCanceled(clock);
        if (!canceled.IsSuccess)
        {
            return;
        }

        await repository.SaveChangesAsync(cancellationToken);
    }

    private Task PublishPaymentSucceeded(Payment payment, CancellationToken cancellationToken) =>
        publisher.Publish(new PaymentSucceeded(
            payment.Id,
            payment.UserId,
            payment.CourseId ?? Guid.Empty,
            payment.Amount,
            payment.Currency,
            clock.UtcNow), cancellationToken);

    private Task PublishPaymentFailed(Payment payment, string? reason, CancellationToken cancellationToken) =>
        publisher.Publish(new PaymentFailed(
            payment.Id,
            payment.UserId,
            payment.CourseId,
            payment.Amount,
            payment.Currency,
            reason,
            clock.UtcNow), cancellationToken);

    private static Result<T> Fail<T>(Error error) => Result<T>.Failure(error);
    private static Result<T> Fail<T>(string code, string description, ErrorType type = ErrorType.Failure) =>
        Result<T>.Failure(new Error(code, description, type));
    private static Result Fail(Error error) => Result.Failure(error);
    private static Result Fail(string code, string description, ErrorType type = ErrorType.Failure) =>
        Result.Failure(new Error(code, description, type));
}
