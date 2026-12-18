using Lms.Modules.Payments.Domain;

namespace Lms.Modules.Payments.Data;

/// <summary>Persistence seam for Payments aggregates and audit records.</summary>
public interface IPaymentRepository
{
    Task<Payment?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Payment?> FindByPaymentIntentIdAsync(string paymentIntentId, CancellationToken cancellationToken = default);
    Task<Subscription?> FindByStripeSubscriptionIdAsync(string stripeSubscriptionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Payment>> GetByUserAsync(
        Guid userId,
        PaymentStatus? status,
        CancellationToken cancellationToken = default);
    Task<Subscription?> FindActiveSubscriptionByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
    Task<Subscription?> FindLatestSubscriptionByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
    Task<Subscription?> FindSubscriptionByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Plan?> FindPlanAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Plan>> GetActivePlansAsync(CancellationToken cancellationToken = default);
    Task<Coupon?> FindCouponByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LedgerEntry>> GetLedgerEntriesAsync(
        Guid instructorId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);

    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);
    Task AddAsync(Refund refund, CancellationToken cancellationToken = default);
    Task AddAsync(Subscription subscription, CancellationToken cancellationToken = default);
    Task AddAsync(Plan plan, CancellationToken cancellationToken = default);
    Task AddAsync(Coupon coupon, CancellationToken cancellationToken = default);
    Task AddAsync(LedgerEntry entry, CancellationToken cancellationToken = default);
    Task AddAsync(WebhookEvent webhookEvent, CancellationToken cancellationToken = default);
    Task<bool> WebhookEventExistsAsync(string eventId, CancellationToken cancellationToken = default);
    Task MarkWebhookEventProcessedAsync(string eventId, string type, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
