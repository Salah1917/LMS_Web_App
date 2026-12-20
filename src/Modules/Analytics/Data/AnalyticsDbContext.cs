using Lms.Modules.Analytics.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Analytics.Data;

/// <summary>
/// EF Core DbContext for the Analytics module. Owns the <c>analytics</c>
/// schema with read-model projections.
/// </summary>
public sealed class AnalyticsDbContext : DbContext
{
    public AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : base(options) { }

    public DbSet<DailyEnrollment> DailyEnrollments => Set<DailyEnrollment>();
    public DbSet<CourseMetrics> CourseMetrics => Set<CourseMetrics>();
    public DbSet<LessonMetrics> LessonMetrics => Set<LessonMetrics>();
    public DbSet<RatingDistribution> RatingDistributions => Set<RatingDistribution>();
    public DbSet<StudentEnrollment> StudentEnrollments => Set<StudentEnrollment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("analytics");

        modelBuilder.Entity<DailyEnrollment>(entity =>
        {
            entity.ToTable("DailyEnrollments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DateKey).IsRequired().HasMaxLength(16);
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.EnrollmentCount).IsRequired();
            entity.Property(e => e.OccurredAt).IsRequired();

            entity.HasIndex(e => new { e.DateKey, e.CourseId })
                .IsUnique()
                .HasDatabaseName("ux_daily_enrollments_date_course");
            entity.HasIndex(e => e.CourseId)
                .HasDatabaseName("ix_daily_enrollments_course");
            entity.HasIndex(e => e.DateKey)
                .HasDatabaseName("ix_daily_enrollments_date");
        });

        modelBuilder.Entity<CourseMetrics>(entity =>
        {
            entity.ToTable("CourseMetrics");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.InstructorId).IsRequired();
            entity.Property(e => e.TotalEnrollments).IsRequired();
            entity.Property(e => e.TotalCompletions).IsRequired();
            entity.Property(e => e.TotalRevenue).IsRequired().HasColumnType("decimal(18,4)");
            entity.Property(e => e.TotalRefunds).IsRequired().HasColumnType("decimal(18,4)");
            entity.Property(e => e.Currency).IsRequired().HasMaxLength(3);
            entity.Property(e => e.UpdatedAt).IsRequired();

            entity.HasIndex(e => e.CourseId)
                .IsUnique()
                .HasDatabaseName("ux_course_metrics_course");
            entity.HasIndex(e => e.InstructorId)
                .HasDatabaseName("ix_course_metrics_instructor");
        });

        modelBuilder.Entity<LessonMetrics>(entity =>
        {
            entity.ToTable("LessonMetrics");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.LessonId).IsRequired();
            entity.Property(e => e.StartedCount).IsRequired();
            entity.Property(e => e.CompletedCount).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();

            entity.HasIndex(e => new { e.CourseId, e.LessonId })
                .IsUnique()
                .HasDatabaseName("ux_lesson_metrics_course_lesson");
        });

        modelBuilder.Entity<RatingDistribution>(entity =>
        {
            entity.ToTable("RatingDistributions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.Rating).IsRequired();
            entity.Property(e => e.Count).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();

            entity.HasIndex(e => new { e.CourseId, e.Rating })
                .IsUnique()
                .HasDatabaseName("ux_rating_distributions_course_rating");
        });

        modelBuilder.Entity<StudentEnrollment>(entity =>
        {
            entity.ToTable("StudentEnrollments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.EnrolledAt).IsRequired();

            entity.HasIndex(e => new { e.UserId, e.CourseId })
                .IsUnique()
                .HasDatabaseName("ux_student_enrollments_user_course");
            entity.HasIndex(e => e.CourseId)
                .HasDatabaseName("ix_student_enrollments_course");
            entity.HasIndex(e => e.UserId)
                .HasDatabaseName("ix_student_enrollments_user");
        });

        base.OnModelCreating(modelBuilder);
    }
}
