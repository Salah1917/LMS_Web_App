using Lms.Modules.Progress.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Progress.Data;

/// <summary>
/// EF Core DbContext for the Progress module. Owns the <c>progress</c> schema.
/// </summary>
public sealed class ProgressDbContext : DbContext
{
    public ProgressDbContext(DbContextOptions<ProgressDbContext> options) : base(options) { }

    public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
    public DbSet<QuizResult> QuizResults => Set<QuizResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("progress");

        modelBuilder.Entity<LessonProgress>(entity =>
        {
            entity.ToTable("LessonProgresses");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.LessonId).IsRequired();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.PositionSeconds).IsRequired();
            entity.Property(e => e.DurationSeconds).IsRequired();
            entity.Property(e => e.CompletedAt);
            entity.Property(e => e.LastActivityAt).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();

            entity.HasIndex(e => new { e.UserId, e.LessonId })
                .IsUnique()
                .HasDatabaseName("ux_progress_user_lesson");
            entity.HasIndex(e => new { e.UserId, e.CourseId })
                .HasDatabaseName("ix_progress_user_course");
            entity.HasIndex(e => new { e.CourseId, e.LastActivityAt })
                .HasDatabaseName("ix_progress_course_activity");
        });

        modelBuilder.Entity<QuizResult>(entity =>
        {
            entity.ToTable("QuizResults");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.LessonId);
            entity.Property(e => e.QuizId).IsRequired();
            entity.Property(e => e.Score).IsRequired();
            entity.Property(e => e.MaxScore).IsRequired();
            entity.Property(e => e.CompletedAt).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();

            entity.HasIndex(e => new { e.UserId, e.CourseId, e.QuizId })
                .IsUnique()
                .HasDatabaseName("ux_quiz_user_course_quiz");
            entity.HasIndex(e => new { e.UserId, e.CourseId })
                .HasDatabaseName("ix_quiz_user_course");
        });

        base.OnModelCreating(modelBuilder);
    }
}