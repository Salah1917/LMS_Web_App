using Lms.Modules.Enrollment.Domain;
using Microsoft.EntityFrameworkCore;
using EnrollmentAggregate = Lms.Modules.Enrollment.Domain.Enrollment;

namespace Lms.Modules.Enrollment.Data;

/// <summary>EF Core implementation of <see cref="IEnrollmentRepository"/>.</summary>
public sealed class EnrollmentRepository(EnrollmentDbContext db) : IEnrollmentRepository
{
    public Task<EnrollmentAggregate?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Enrollments.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<EnrollmentAggregate?> FindByUserAndCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        db.Enrollments.FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId, cancellationToken);

    public Task<EnrollmentAggregate?> FindByPaymentIdAsync(
        string paymentId,
        CancellationToken cancellationToken = default) =>
        db.Enrollments.FirstOrDefaultAsync(e => e.PaymentId == paymentId, cancellationToken);

    public async Task<IReadOnlyList<EnrollmentAggregate>> GetByUserAsync(
        Guid userId,
        EnrollmentStatus? status,
        CancellationToken cancellationToken = default) =>
        await db.Enrollments
            .Where(e => e.UserId == userId && (status == null || e.Status == status.Value))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(EnrollmentAggregate enrollment, CancellationToken cancellationToken = default)
    {
        await db.Enrollments.AddAsync(enrollment, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRefundRequestAsync(RefundRequest request, CancellationToken cancellationToken = default)
    {
        await db.RefundRequests.AddAsync(request, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<RefundRequest?> FindRefundRequestByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        db.RefundRequests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
