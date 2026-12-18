using Lms.Modules.Enrollment.Domain;
using EnrollmentAggregate = Lms.Modules.Enrollment.Domain.Enrollment;

namespace Lms.Modules.Enrollment.Data;

/// <summary>Persistence seam for Enrollment aggregates and refund audit records.</summary>
public interface IEnrollmentRepository
{
    Task<EnrollmentAggregate?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EnrollmentAggregate?> FindByUserAndCourseAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default);
    Task<EnrollmentAggregate?> FindByPaymentIdAsync(string paymentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EnrollmentAggregate>> GetByUserAsync(
        Guid userId,
        EnrollmentStatus? status,
        CancellationToken cancellationToken = default);

    Task AddAsync(EnrollmentAggregate enrollment, CancellationToken cancellationToken = default);
    Task AddRefundRequestAsync(RefundRequest request, CancellationToken cancellationToken = default);
    Task<RefundRequest?> FindRefundRequestByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
