using Lms.Modules.Payments.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Payments.Data;

/// <summary>EF Core implementation of <see cref="IPaymentRepository"/>.</summary>
public sealed class PaymentRepository(PaymentsDbContext db) : IPaymentRepository
{
    public Task<Payment?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Payments.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Payment?> FindByPaymentIntentIdAsync(
        string paymentIntentId,
        CancellationToken cancellationToken = default) =>
        db.Payments.FirstOrDefaultAsync(p => p.PaymentIntentId == paymentIntentId, cancellationToken);

    public Task<Subscription?> FindByStripeSubscriptionIdAsync(
        string stripeSubscriptionId,
        CancellationToken cancellationToken = default) =>
        db.Subscriptions.FirstOrDefaultAsync(s => s.StripeSubscriptionId == stripeSubscriptionId, cancellationToken);

    public async Task<IReadOnlyList<Payment>> GetByUserAsync(
        Guid userId,
        PaymentStatus? status,
        CancellationToken cancellationToken = default) =>
        await db.Payments
            .Where(p => p.UserId == userId && (status == null || p.Status == status.Value))
            .ToListAsync(cancellationToken);

    public Task<Subscription?> FindActiveSubscriptionByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        db.Subscriptions.FirstOrDefaultAsync(s => s.UserId == userId && s.Status == SubscriptionStatus.Active, cancellationToken);

    public Task<Subscription?> FindSubscriptionByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<Plan?> FindPlanAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Plans.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Subscription?> FindLatestSubscriptionByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        db.Subscriptions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Plan>> GetActivePlansAsync(CancellationToken cancellationToken = default) =>
        await db.Plans.Where(p => p.IsActive).ToListAsync(cancellationToken);

    public Task<Coupon?> FindCouponByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        db.Coupons.FirstOrDefaultAsync(c => c.Code == code, cancellationToken);

    public async Task<IReadOnlyList<LedgerEntry>> GetLedgerEntriesAsync(
        Guid instructorId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var query = db.LedgerEntries.Where(l => l.InstructorId == instructorId);
        if (from.HasValue)
        {
            query = query.Where(l => l.CreatedAt >= from.Value);
        }
        if (to.HasValue)
        {
            query = query.Where(l => l.CreatedAt <= to.Value);
        }
        return await query.OrderByDescending(l => l.CreatedAt).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        await db.Payments.AddAsync(payment, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddAsync(Refund refund, CancellationToken cancellationToken = default)
    {
        await db.Refunds.AddAsync(refund, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddAsync(Subscription subscription, CancellationToken cancellationToken = default)
    {
        await db.Subscriptions.AddAsync(subscription, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddAsync(Plan plan, CancellationToken cancellationToken = default)
    {
        await db.Plans.AddAsync(plan, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddAsync(Coupon coupon, CancellationToken cancellationToken = default)
    {
        await db.Coupons.AddAsync(coupon, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddAsync(LedgerEntry entry, CancellationToken cancellationToken = default)
    {
        await db.LedgerEntries.AddAsync(entry, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddAsync(WebhookEvent webhookEvent, CancellationToken cancellationToken = default)
    {
        await db.WebhookEvents.AddAsync(webhookEvent, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> WebhookEventExistsAsync(string eventId, CancellationToken cancellationToken = default) =>
        db.WebhookEvents.AnyAsync(w => w.EventId == eventId, cancellationToken);

    public Task MarkWebhookEventProcessedAsync(string eventId, string type, CancellationToken cancellationToken = default)
    {
        var existing = db.WebhookEvents.FirstOrDefault(w => w.EventId == eventId);
        if (existing is not null)
        {
            return Task.CompletedTask;
        }
        db.WebhookEvents.Add(new WebhookEvent { EventId = eventId, Type = type, ProcessedAt = DateTimeOffset.UtcNow });
        return db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
