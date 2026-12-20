using Lms.Modules.Quizzes.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Quizzes.Data;

public sealed class QuizzesDbContext(DbContextOptions<QuizzesDbContext> options) : DbContext(options)
{
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<QuizVersion> QuizVersions => Set<QuizVersion>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Option> Options => Set<Option>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<AttemptAnswer> AttemptAnswers => Set<AttemptAnswer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("quizzes");

        modelBuilder.Entity<Quiz>(e =>
        {
            e.ToTable("Quizzes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.CourseId).IsRequired();
            e.Property(x => x.InstructorId).IsRequired();
            e.Property(x => x.LatestVersionNumber).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.UpdatedAt).IsRequired();
            e.HasIndex(x => x.CourseId).HasDatabaseName("ix_quizzes_course");
            e.HasIndex(x => x.LessonId).HasDatabaseName("ix_quizzes_lesson");
            e.HasMany(x => x.Versions).WithOne().HasForeignKey(v => v.QuizId).OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Versions).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<QuizVersion>(e =>
        {
            e.ToTable("QuizVersions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.QuizId).IsRequired();
            e.Property(x => x.VersionNumber).IsRequired();
            e.Property(x => x.PassPercent).IsRequired();
            e.Property(x => x.MaxAttempts).IsRequired();
            e.Property(x => x.ShuffleQuestions).IsRequired();
            e.Property(x => x.ShuffleOptions).IsRequired();
            e.Property(x => x.ShowAnswersAfter).HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.UpdatedAt).IsRequired();
            e.HasIndex(x => new { x.QuizId, x.VersionNumber }).IsUnique().HasDatabaseName("ux_quiz_versions_quiz_version");
            e.HasMany(x => x.Questions).WithOne().HasForeignKey(q => q.QuizVersionId).OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Questions).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Question>(e =>
        {
            e.ToTable("Questions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.QuizVersionId).IsRequired();
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.Text).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Points).IsRequired();
            e.Property(x => x.SortOrder).IsRequired();
            e.Property(x => x.PartialCredit).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.UpdatedAt).IsRequired();
            e.HasIndex(x => x.QuizVersionId).HasDatabaseName("ix_questions_quiz_version");
            e.HasMany(x => x.Options).WithOne().HasForeignKey(o => o.QuestionId).OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Options).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Option>(e =>
        {
            e.ToTable("Options");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.QuestionId).IsRequired();
            e.Property(x => x.Text).HasMaxLength(500).IsRequired();
            e.Property(x => x.IsCorrect).IsRequired();
            e.Property(x => x.SortOrder).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();
            e.HasIndex(x => x.QuestionId).HasDatabaseName("ix_options_question");
        });

        modelBuilder.Entity<QuizAttempt>(e =>
        {
            e.ToTable("QuizAttempts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(x => x.ScorePercent).HasPrecision(5, 2);
            e.Property(x => x.ShuffledQuestionOrderJson).HasColumnType("nvarchar(max)").IsRequired();
            e.Property(x => x.ShuffledOptionOrderJson).HasColumnType("nvarchar(max)").IsRequired();
            e.Property(x => x.StartedAt).IsRequired();
            e.HasIndex(x => new { x.QuizId, x.UserId }).HasDatabaseName("ix_attempts_quiz_user");
            e.HasIndex(x => new { x.QuizId, x.UserId, x.Status }).HasDatabaseName("ix_attempts_quiz_user_status");
            e.HasMany(x => x.Answers).WithOne().HasForeignKey(a => a.AttemptId).OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Answers).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<AttemptAnswer>(e =>
        {
            e.ToTable("AttemptAnswers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.SelectedOptionIdsJson).HasColumnType("nvarchar(max)").IsRequired();
            e.Property(x => x.CorrectOptionIdsJson).HasColumnType("nvarchar(max)").IsRequired();
            e.Property(x => x.PointsAwarded).HasPrecision(10, 2).IsRequired();
            e.HasIndex(x => x.AttemptId).HasDatabaseName("ix_answers_attempt");
            e.HasIndex(x => new { x.AttemptId, x.QuestionId }).IsUnique().HasDatabaseName("ux_answers_attempt_question");
        });

        base.OnModelCreating(modelBuilder);
    }
}
