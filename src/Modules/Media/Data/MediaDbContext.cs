using Lms.Modules.Media.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Media.Data;

/// <summary>
/// EF Core DbContext for the Media module. Owns the <c>media</c> schema.
/// </summary>
public sealed class MediaDbContext : DbContext
{
    public MediaDbContext(DbContextOptions<MediaDbContext> options) : base(options) { }

    public DbSet<VideoAsset> Videos => Set<VideoAsset>();
    public DbSet<VideoRendition> VideoRenditions => Set<VideoRendition>();
    public DbSet<LessonResource> Resources => Set<LessonResource>();
    public DbSet<ImageAsset> Images => Set<ImageAsset>();
    public DbSet<ImageVariant> ImageVariants => Set<ImageVariant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("media");

        modelBuilder.Entity<VideoAsset>(entity =>
        {
            entity.ToTable("Videos");
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Id).ValueGeneratedNever();
            entity.Property(v => v.LessonId).IsRequired();
            entity.Property(v => v.InstructorId).IsRequired();
            entity.Property(v => v.OriginalFileName).HasMaxLength(VideoAsset.MaxFileNameLength).IsRequired();
            entity.Property(v => v.ContentType).HasMaxLength(VideoAsset.MaxContentTypeLength).IsRequired();
            entity.Property(v => v.RawObjectKey).HasMaxLength(VideoAsset.MaxKeyLength).IsRequired();
            entity.Property(v => v.State).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(v => v.ProgressPercent).IsRequired();
            entity.Property(v => v.Attempts).IsRequired();
            entity.Property(v => v.ErrorMessage).HasMaxLength(VideoAsset.MaxErrorLength);
            entity.Property(v => v.MasterPlaylistKey).HasMaxLength(VideoAsset.MaxKeyLength);
            entity.Property(v => v.ThumbnailKey).HasMaxLength(VideoAsset.MaxKeyLength);
            entity.Property(v => v.CreatedAt).IsRequired();
            entity.Property(v => v.UpdatedAt).IsRequired();

            entity.HasMany(v => v.Renditions)
                .WithOne()
                .HasForeignKey(r => r.VideoAssetId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(v => v.LessonId).IsUnique().HasDatabaseName("ix_media_videos_lesson_id");
            entity.HasIndex(v => v.InstructorId).HasDatabaseName("ix_media_videos_instructor_id");
            entity.HasIndex(v => v.State).HasDatabaseName("ix_media_videos_state");
        });

        modelBuilder.Entity<VideoRendition>(entity =>
        {
            entity.ToTable("VideoRenditions");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).ValueGeneratedNever();
            entity.Property(r => r.Label).HasMaxLength(20).IsRequired();
            entity.Property(r => r.Width).IsRequired();
            entity.Property(r => r.Height).IsRequired();
            entity.Property(r => r.PlaylistKey).HasMaxLength(1000).IsRequired();
            entity.HasIndex(r => new { r.VideoAssetId, r.Label })
                .IsUnique()
                .HasDatabaseName("ix_media_renditions_asset_label");
        });

        modelBuilder.Entity<LessonResource>(entity =>
        {
            entity.ToTable("LessonResources");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).ValueGeneratedNever();
            entity.Property(r => r.LessonId).IsRequired();
            entity.Property(r => r.InstructorId).IsRequired();
            entity.Property(r => r.FileName).HasMaxLength(LessonResource.MaxFileNameLength).IsRequired();
            entity.Property(r => r.ContentType).HasMaxLength(LessonResource.MaxContentTypeLength).IsRequired();
            entity.Property(r => r.ObjectKey).HasMaxLength(LessonResource.MaxKeyLength).IsRequired();
            entity.Property(r => r.SizeBytes).IsRequired();
            entity.Property(r => r.CreatedAt).IsRequired();

            entity.HasIndex(r => r.LessonId).HasDatabaseName("ix_media_resources_lesson_id");
        });

        modelBuilder.Entity<ImageAsset>(entity =>
        {
            entity.ToTable("Images");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id).ValueGeneratedNever();
            entity.Property(i => i.OwnerId).IsRequired();
            entity.Property(i => i.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(i => i.OriginalFileName).HasMaxLength(ImageAsset.MaxFileNameLength).IsRequired();
            entity.Property(i => i.ContentType).HasMaxLength(ImageAsset.MaxContentTypeLength).IsRequired();
            entity.Property(i => i.OriginalObjectKey).HasMaxLength(ImageAsset.MaxKeyLength).IsRequired();
            entity.Property(i => i.SizeBytes).IsRequired();
            entity.Property(i => i.CreatedAt).IsRequired();

            entity.HasMany(i => i.Variants)
                .WithOne()
                .HasForeignKey(v => v.ImageAssetId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(i => i.OwnerId).HasDatabaseName("ix_media_images_owner_id");
        });

        modelBuilder.Entity<ImageVariant>(entity =>
        {
            entity.ToTable("ImageVariants");
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Id).ValueGeneratedNever();
            entity.Property(v => v.Label).HasMaxLength(20).IsRequired();
            entity.Property(v => v.Width).IsRequired();
            entity.Property(v => v.Height).IsRequired();
            entity.Property(v => v.ObjectKey).HasMaxLength(ImageAsset.MaxKeyLength).IsRequired();
            entity.HasIndex(v => new { v.ImageAssetId, v.Label })
                .IsUnique()
                .HasDatabaseName("ix_media_image_variants_asset_label");
        });

        base.OnModelCreating(modelBuilder);
    }
}
