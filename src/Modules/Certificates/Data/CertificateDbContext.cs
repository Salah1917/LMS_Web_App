using Lms.Modules.Certificates.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Certificates.Data;

/// <summary>
/// EF Core DbContext for the Certificates module. Owns the <c>certificates</c>
/// schema.
/// </summary>
public sealed class CertificateDbContext : DbContext
{
    public CertificateDbContext(DbContextOptions<CertificateDbContext> options) : base(options) { }

    public DbSet<Certificate> Certificates => Set<Certificate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("certificates");

        modelBuilder.Entity<Certificate>(entity =>
        {
            entity.ToTable("Certificates");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.StudentName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.CourseTitle).IsRequired().HasMaxLength(200);
            entity.Property(e => e.InstructorName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.CompletionPercent).HasPrecision(5, 2);
            entity.Property(e => e.CompletedAt).IsRequired();
            entity.Property(e => e.IssuedAt).IsRequired();
            entity.Property(e => e.VerificationCode).IsRequired().HasMaxLength(32);
            entity.Property(e => e.PdfStorageKey).IsRequired().HasMaxLength(500);
            entity.Property(e => e.PdfContentType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();

            entity.HasIndex(e => new { e.UserId, e.CourseId })
                .IsUnique()
                .HasDatabaseName("ux_certificates_user_course");
            entity.HasIndex(e => e.VerificationCode)
                .IsUnique()
                .HasDatabaseName("ux_certificates_verification_code");
            entity.HasIndex(e => new { e.UserId, e.IssuedAt })
                .HasDatabaseName("ix_certificates_user_issued");
        });

        base.OnModelCreating(modelBuilder);
    }
}