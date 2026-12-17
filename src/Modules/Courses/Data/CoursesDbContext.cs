using Lms.Modules.Courses.Domain;
using Lms.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Lms.Modules.Courses.Data;

/// <summary>
/// EF Core DbContext for the Courses module. Owns the <c>courses</c> schema.
/// </summary>
public sealed class CoursesDbContext : DbContext
{
    public CoursesDbContext(DbContextOptions<CoursesDbContext> options) : base(options) { }

    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("courses");

        // Course
        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).ValueGeneratedNever();
            entity.Property(c => c.Title).HasMaxLength(Course.MaxTitleLength).IsRequired();
            entity.Property(c => c.Subtitle).HasMaxLength(Course.MaxSubtitleLength);
            entity.Property(c => c.Description).HasMaxLength(Course.MaxDescriptionLength).IsRequired();
            entity.Property(c => c.Language).HasMaxLength(10).IsRequired();
            entity.Property(c => c.Level).HasMaxLength(20).IsRequired();
            entity.Property(c => c.ThumbnailUrl).HasMaxLength(500);
            entity.Property(c => c.CreatedAt).IsRequired();
            entity.Property(c => c.UpdatedAt).IsRequired();
            entity.Property(c => c.PublishedAt);
            entity.Property(c => c.StudentCount).IsRequired();
            entity.Property(c => c.AverageRating).HasPrecision(3, 2).IsRequired();
            entity.Property(c => c.RatingCount).IsRequired();
            entity.Property(c => c.TotalDurationSeconds).IsRequired();
            entity.Property(c => c.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            // Value objects
            entity.OwnsOne(c => c.Price, price =>
            {
                price.Property(p => p.Amount).HasColumnName("price_amount").IsRequired();
                price.Property(p => p.Currency).HasColumnName("price_currency").HasMaxLength(3).IsRequired();
            });
            entity.OwnsOne(c => c.Slug, slug =>
            {
                slug.Property(s => s.Value).HasColumnName("slug").HasMaxLength(Slug.MaxLength).IsRequired();
                slug.HasIndex(s => s.Value).IsUnique().HasDatabaseName("ix_courses_slug");
            });

            // Collections as JSON
            entity.Property(c => c.LearningOutcomes)
                .HasConversion(
                    v => string.Join('|', v),
                    v => v.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList())
                .HasColumnType("nvarchar(max)");
            entity.Property(c => c.Requirements)
                .HasConversion(
                    v => string.Join('|', v),
                    v => v.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList())
                .HasColumnType("nvarchar(max)");
            entity.Property(c => c.Tags)
                .HasConversion(
                    v => string.Join('|', v),
                    v => v.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList())
                .HasColumnType("nvarchar(max)");

            // Relationships
            entity.HasOne<Category>()
                .WithMany()
                .HasForeignKey(c => c.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(c => c.InstructorId).HasDatabaseName("ix_courses_instructor_id");
            entity.HasIndex(c => c.CategoryId).HasDatabaseName("ix_courses_category_id");
            entity.HasIndex(c => c.Status).HasDatabaseName("ix_courses_status");
        });

        // Section
        modelBuilder.Entity<Section>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Id).ValueGeneratedNever();
            entity.Property(s => s.Title).HasMaxLength(Section.MaxTitleLength).IsRequired();
            entity.Property(s => s.SortOrder).IsRequired();
            entity.Property(s => s.CreatedAt).IsRequired();
            entity.Property(s => s.UpdatedAt).IsRequired();
            entity.Property(s => s.DeletedAt);
            entity.HasQueryFilter(s => !s.DeletedAt.HasValue);

            entity.HasOne<Course>()
                .WithMany(c => c.Sections)
                .HasForeignKey(s => s.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(s => s.CourseId).HasDatabaseName("ix_sections_course_id");
            entity.HasIndex(s => new { s.CourseId, s.SortOrder }).HasDatabaseName("ix_sections_course_sort");
        });

        // Lesson
        modelBuilder.Entity<Lesson>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Id).ValueGeneratedNever();
            entity.Property(l => l.Title).HasMaxLength(Lesson.MaxTitleLength).IsRequired();
            entity.Property(l => l.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(l => l.DurationSeconds).IsRequired();
            entity.Property(l => l.IsPreview).IsRequired();
            entity.Property(l => l.SortOrder).IsRequired();
            entity.Property(l => l.Content).HasColumnType("nvarchar(max)");
            entity.Property(l => l.VideoUrl).HasMaxLength(500);
            entity.Property(l => l.VideoState).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(l => l.ResourceUrl).HasMaxLength(500);
            entity.Property(l => l.CreatedAt).IsRequired();
            entity.Property(l => l.UpdatedAt).IsRequired();
            entity.Property(l => l.DeletedAt);
            entity.HasQueryFilter(l => !l.DeletedAt.HasValue);

            entity.HasOne<Section>()
                .WithMany(s => s.Lessons)
                .HasForeignKey(l => l.SectionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(l => l.SectionId).HasDatabaseName("ix_lessons_section_id");
            entity.HasIndex(l => new { l.SectionId, l.SortOrder }).HasDatabaseName("ix_lessons_section_sort");
        });

        // Category
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).ValueGeneratedNever();
            entity.Property(c => c.Name).HasMaxLength(Category.MaxNameLength).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(Category.MaxDescriptionLength);
            entity.Property(c => c.SortOrder).IsRequired();
            entity.Property(c => c.CourseCount).IsRequired();
            entity.Property(c => c.CreatedAt).IsRequired();
            entity.Property(c => c.UpdatedAt).IsRequired();

            entity.HasOne<Category>()
                .WithMany(c => c.Children)
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(c => c.ParentId).HasDatabaseName("ix_categories_parent_id");
            entity.HasIndex(c => new { c.ParentId, c.SortOrder }).HasDatabaseName("ix_categories_parent_sort");
        });

        // Review
        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).ValueGeneratedNever();
            entity.Property(r => r.Rating)
                .HasConversion(r => r.Value, v => Rating.Create(v).Value)
                .IsRequired();
            entity.Property(r => r.Comment).HasMaxLength(Review.MaxCommentLength);
            entity.Property(r => r.CreatedAt).IsRequired();
            entity.Property(r => r.UpdatedAt).IsRequired();

            entity.HasOne<Course>()
                .WithMany()
                .HasForeignKey(r => r.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => new { r.CourseId, r.StudentId }).IsUnique().HasDatabaseName("ix_reviews_course_student");
            entity.HasIndex(r => r.CourseId).HasDatabaseName("ix_reviews_course_id");
        });

        base.OnModelCreating(modelBuilder);
    }
}