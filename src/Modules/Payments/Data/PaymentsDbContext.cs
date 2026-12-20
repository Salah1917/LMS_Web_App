using Lms.Modules.Payments.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Payments.Data;

/// <summary>
/// EF Core DbContext for the Payments module. Owns the <c>payments</c> schema.
/// </summary>
public sealed class PaymentsDbContext : DbContext
{
    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options) { }

    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("payments");

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.CourseId);
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(e => e.Source).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(e => e.PaymentIntentId).HasMaxLength(Payment.MaxPaymentIntentIdLength);
            entity.Property(e => e.PriceSnapshot).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(e => e.CouponCode).HasMaxLength(Payment.MaxCouponCodeLength);
            entity.Property(e => e.CouponDiscount).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.SucceededAt);
            entity.Property(e => e.FailedAt);
            entity.Property(e => e.FailureReason).HasMaxLength(Payment.MaxFailureReasonLength);

            entity.HasIndex(e => e.UserId).HasDatabaseName("ix_payment_user_id");
            entity.HasIndex(e => e.CourseId).HasDatabaseName("ix_payment_course_id");
            entity.HasIndex(e => e.PaymentIntentId)
                .IsUnique()
                .HasFilter("[PaymentIntentId] IS NOT NULL")
                .HasDatabaseName("ux_payment_payment_intent_id");
        });

        modelBuilder.Entity<Refund>(entity =>
        {
            entity.ToTable("Refunds");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).ValueGeneratedNever();
            entity.Property(r => r.PaymentId).IsRequired();
            entity.Property(r => r.Amount).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(r => r.Reason).HasMaxLength(Refund.MaxReasonLength);
            entity.Property(r => r.ProviderRefundId).HasMaxLength(Refund.MaxProviderRefundIdLength);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(r => r.CreatedAt).IsRequired();

            entity.HasIndex(r => r.PaymentId).HasDatabaseName("ix_refund_payment_id");
        });

        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.ToTable("Subscriptions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Id).ValueGeneratedNever();
            entity.Property(s => s.UserId).IsRequired();
            entity.Property(s => s.PlanId).IsRequired();
            entity.Property(s => s.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(s => s.StripeSubscriptionId).HasMaxLength(Subscription.MaxStripeSubscriptionIdLength);
            entity.Property(s => s.CurrentPeriodStart).IsRequired();
            entity.Property(s => s.CurrentPeriodEnd).IsRequired();
            entity.Property(s => s.CancelAtPeriodEnd).IsRequired();
            entity.Property(s => s.CanceledAt);
            entity.Property(s => s.CreatedAt).IsRequired();

            entity.HasIndex(s => s.UserId).HasDatabaseName("ix_subscription_user_id");
            entity.HasIndex(s => s.StripeSubscriptionId)
                .IsUnique()
                .HasFilter("[StripeSubscriptionId] IS NOT NULL")
                .HasDatabaseName("ux_subscription_stripe_subscription_id");
        });

        modelBuilder.Entity<Plan>(entity =>
        {
            entity.ToTable("Plans");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).ValueGeneratedNever();
            entity.Property(p => p.Name).HasMaxLength(Plan.MaxNameLength).IsRequired();
            entity.Property(p => p.Interval).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(p => p.Price).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(p => p.Currency).HasMaxLength(Plan.MaxCurrencyLength).IsRequired();
            entity.Property(p => p.Features)
                .HasConversion(
                    v => string.Join(';', v),
                    v => string.IsNullOrWhiteSpace(v) ? new List<string>() : v.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList())
                .IsRequired();
            entity.Property(p => p.IsActive).IsRequired();
        });

        modelBuilder.Entity<Coupon>(entity =>
        {
            entity.ToTable("Coupons");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).ValueGeneratedNever();
            entity.Property(c => c.Code).HasMaxLength(Coupon.MaxCodeLength).IsRequired();
            entity.Property(c => c.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(c => c.Value).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(c => c.ExpiresAt);
            entity.Property(c => c.MaxUses).IsRequired();
            entity.Property(c => c.UsedCount).IsRequired();
            entity.Property(c => c.IsActive).IsRequired();
            entity.Property(c => c.CreatedAt).IsRequired();

            entity.HasIndex(c => c.Code).IsUnique().HasDatabaseName("ux_coupon_code");
        });

        modelBuilder.Entity<LedgerEntry>(entity =>
        {
            entity.ToTable("LedgerEntries");
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Id).ValueGeneratedNever();
            entity.Property(l => l.InstructorId).IsRequired();
            entity.Property(l => l.PaymentId);
            entity.Property(l => l.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(l => l.Gross).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(l => l.PlatformFeePercent).HasColumnType("decimal(5,2)").IsRequired();
            entity.Property(l => l.PlatformFee).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(l => l.InstructorShare).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(l => l.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(l => l.Reason).HasMaxLength(LedgerEntry.MaxReasonLength);
            entity.Property(l => l.CreatedAt).IsRequired();

            entity.HasIndex(l => l.InstructorId).HasDatabaseName("ix_ledger_entry_instructor_id");
            entity.HasIndex(l => l.PaymentId).HasDatabaseName("ix_ledger_entry_payment_id");
            entity.HasIndex(l => l.CreatedAt).HasDatabaseName("ix_ledger_entry_created_at");
        });

        modelBuilder.Entity<WebhookEvent>(entity =>
        {
            entity.ToTable("WebhookEvents");
            entity.HasKey(w => w.EventId);
            entity.Property(w => w.EventId).HasMaxLength(200).IsRequired();
            entity.Property(w => w.Type).HasMaxLength(100).IsRequired();
            entity.Property(w => w.ProcessedAt).IsRequired();

            entity.HasIndex(w => w.Type).HasDatabaseName("ix_webhook_event_type");
        });

        base.OnModelCreating(modelBuilder);
    }
}

/// <summary>Processed webhook event used for idempotency.</summary>
public sealed class WebhookEvent
{
    public string EventId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTimeOffset ProcessedAt { get; set; }
}
