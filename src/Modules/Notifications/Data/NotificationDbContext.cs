using Lms.Modules.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Notifications.Data;

/// <summary>
/// EF Core DbContext for the Notifications module. Owns the <c>notifications</c>
/// schema.
/// </summary>
public sealed class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options) { }

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("notifications");

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.Channel).IsRequired();
            entity.Property(e => e.Type).IsRequired();
            entity.Property(e => e.RecipientEmail).IsRequired().HasMaxLength(320);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Body).IsRequired();
            entity.Property(e => e.TemplateName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Metadata).HasMaxLength(1000);
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.SentAt);
            entity.Property(e => e.ReadAt);
            entity.Property(e => e.RetryCount).IsRequired();
            entity.Property(e => e.NextRetryAt);

            entity.HasIndex(e => new { e.UserId, e.CreatedAt })
                .HasDatabaseName("ix_notifications_user_created");
            entity.HasIndex(e => new { e.UserId, e.Status })
                .HasDatabaseName("ix_notifications_user_status");
            entity.HasIndex(e => e.Status)
                .HasDatabaseName("ix_notifications_status");
            entity.HasIndex(e => e.NextRetryAt)
                .HasDatabaseName("ix_notifications_next_retry");
        });

        modelBuilder.Entity<NotificationPreference>(entity =>
        {
            entity.ToTable("NotificationPreferences");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.EmailEnabled).IsRequired();
            entity.Property(e => e.PromotionalEmailsEnabled).IsRequired();
            entity.Property(e => e.Language).IsRequired().HasMaxLength(10);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();

            entity.HasIndex(e => e.UserId)
                .IsUnique()
                .HasDatabaseName("ux_notification_preferences_user");
        });

        base.OnModelCreating(modelBuilder);
    }
}