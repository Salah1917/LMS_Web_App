using Lms.Modules.Certificates.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Certificates.Data;

/// <summary>EF Core implementation of <see cref="ICertificateRepository"/>.</summary>
public sealed class CertificateRepository(CertificateDbContext db) : ICertificateRepository
{
    public Task<Certificate?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Certificates.FirstOrDefaultAsync(certificate => certificate.Id == id, cancellationToken);

    public Task<Certificate?> FindByVerificationCodeAsync(
        string verificationCode,
        CancellationToken cancellationToken = default) =>
        db.Certificates
            .FirstOrDefaultAsync(
                certificate => certificate.VerificationCode == verificationCode,
                cancellationToken);

    public Task<Certificate?> FindByUserAndCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        db.Certificates
            .FirstOrDefaultAsync(
                certificate => certificate.UserId == userId && certificate.CourseId == courseId,
                cancellationToken);

    public async Task<IReadOnlyList<Certificate>> GetByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var certificates = await db.Certificates
            .AsNoTracking()
            .Where(certificate => certificate.UserId == userId)
            .OrderByDescending(certificate => certificate.IssuedAt)
            .ToListAsync(cancellationToken);
        return certificates;
    }

    public async Task AddAsync(Certificate certificate, CancellationToken cancellationToken = default)
    {
        await db.Certificates.AddAsync(certificate, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}