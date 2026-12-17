using Lms.Modules.Users.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lms.Modules.Users.Data.Configurations;

public sealed class UserAuditLogEntryConfiguration : IEntityTypeConfiguration<UserAuditLogEntry>
{
    public void Configure(EntityTypeBuilder<UserAuditLogEntry> builder)
    {
        builder.ToTable("user_audit_logs");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(entry => entry.AdminUserId).HasColumnName("admin_user_id").IsRequired();
        builder.Property(entry => entry.TargetUserId).HasColumnName("target_user_id").IsRequired();
        builder.Property(entry => entry.Action)
            .HasColumnName("action")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();
        builder.Property(entry => entry.PreviousStatus)
            .HasColumnName("previous_status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(entry => entry.NewStatus)
            .HasColumnName("new_status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(entry => entry.Reason).HasColumnName("reason").HasMaxLength(1000);
        builder.Property(entry => entry.CreatedAt).HasColumnName("created_at");

        builder.HasIndex(entry => entry.TargetUserId);
        builder.HasIndex(entry => new { entry.TargetUserId, entry.CreatedAt });
        builder.HasIndex(entry => entry.AdminUserId);
    }
}