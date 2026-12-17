using Lms.Modules.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lms.Modules.Auth.Data.Configurations;

public sealed class InstructorApplicationConfiguration : IEntityTypeConfiguration<InstructorApplication>
{
    public void Configure(EntityTypeBuilder<InstructorApplication> builder)
    {
        builder.ToTable("instructor_applications");
        builder.HasKey(application => application.Id);
        builder.Property(application => application.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(application => application.UserId)
            .HasColumnName("user_id");

        builder.HasIndex(application => application.UserId).IsUnique();

        builder.Property(application => application.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(application => application.RejectionReason)
            .HasColumnName("rejection_reason")
            .HasMaxLength(1000);

        builder.Property(application => application.CreatedAt)
            .HasColumnName("created_at");

        builder.Property(application => application.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(application => application.DecidedAt)
            .HasColumnName("decided_at");

        builder.Property(application => application.DecidedByUserId)
            .HasColumnName("decided_by_user_id");

        builder.HasIndex(application => application.Status);

        builder.HasOne(application => application.User)
            .WithMany()
            .HasForeignKey(application => application.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}