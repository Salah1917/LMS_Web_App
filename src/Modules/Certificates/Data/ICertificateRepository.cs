using Lms.Modules.Certificates.Domain;

namespace Lms.Modules.Certificates.Data;

/// <summary>Persistence contract for certificates.</summary>
public interface ICertificateRepository
{
    Task<Certificate?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Certificate?> FindByVerificationCodeAsync(
        string verificationCode,
        CancellationToken cancellationToken = default);

    Task<Certificate?> FindByUserAndCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Certificate>> GetByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task AddAsync(Certificate certificate, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}