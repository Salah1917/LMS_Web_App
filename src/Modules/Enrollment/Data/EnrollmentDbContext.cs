using Lms.Modules.Enrollment.Domain;
using Microsoft.EntityFrameworkCore;
using EnrollmentAggregate = Lms.Modules.Enrollment.Domain.Enrollment;

namespace Lms.Modules.Enrollment.Data;

/// <summary>
/// EF Core DbContext for the Enrollment module. Owns the <c>enrollment</c> schema.
/// </summary>
public sealed class EnrollmentDbContext : DbContext
{
    public EnrollmentDbContext(DbContextOptions<EnrollmentDbContext> options) : base(options) { }

    public DbSet<EnrollmentAggregate> Enrollments => Set<EnrollmentAggregate>();
    public DbSet<RefundRequest> RefundRequests => Set<RefundRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("enrollment");

        modelBuilder.Entity<EnrollmentAggregate>(entity =>
        {
            entity.ToTable("Enrollments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.Source).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(e => e.IsInstructorSelfEnrollment).IsRequired();
            entity.Property(e => e.PaymentId).HasMaxLength(EnrollmentAggregate.MaxPaymentIdLength);
            entity.Property(e => e.EnrolledAt).IsRequired();
            entity.Property(e => e.LastActivityAt).IsRequired();
            entity.Property(e => e.RevokeReason).HasMaxLength(EnrollmentAggregate.MaxReasonLength);

            entity.HasIndex(e => new { e.UserId, e.CourseId })
                .IsUnique()
                .HasDatabaseName("ux_enrollment_user_course");
            entity.HasIndex(e => e.CourseId).HasDatabaseName("ix_enrollment_course_id");
            entity.HasIndex(e => e.PaymentId)
                .IsUnique()
                .HasFilter("[PaymentId] IS NOT NULL")
                .HasDatabaseName("ux_enrollment_payment_id");
        });

        modelBuilder.Entity<RefundRequest>(entity =>
        {
            entity.ToTable("RefundRequests");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).ValueGeneratedNever();
            entity.Property(r => r.EnrollmentId).IsRequired();
            entity.Property(r => r.UserId).IsRequired();
            entity.Property(r => r.CourseId).IsRequired();
            entity.Property(r => r.PaymentId).HasMaxLength(EnrollmentAggregate.MaxPaymentIdLength);
            entity.Property(r => r.Reason).HasMaxLength(RefundRequest.MaxReasonLength);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(r => r.RefundId).HasMaxLength(EnrollmentAggregate.MaxPaymentIdLength);
            entity.Property(r => r.RequestedAt).IsRequired();

            entity.HasIndex(r => r.EnrollmentId).HasDatabaseName("ix_enrollment_refunds_enrollment_id");
            entity.HasIndex(r => r.UserId).HasDatabaseName("ix_enrollment_refunds_user_id");
        });

        base.OnModelCreating(modelBuilder);
    }
}
