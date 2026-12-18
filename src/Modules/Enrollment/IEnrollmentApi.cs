using Lms.Modules.Enrollment.Contracts;
using Lms.Modules.Enrollment.Services;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Enrollment;

/// <summary>
/// Public facade for the Enrollment module. Other modules and <c>Lms.Api</c>
/// depend on this contract only; domain, persistence and handlers stay private.
/// </summary>
public interface IEnrollmentApi : ICourseAccessService
{
    Task<Result<EnrollCourseResponse>> EnrollInCourseAsync(
        Guid courseId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResult<MyEnrollmentResponse>>> GetMyEnrollmentsAsync(
        Guid userId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Result<RefundRequestResponse>> RequestRefundAsync(
        Guid enrollmentId,
        Guid userId,
        string? reason,
        CancellationToken cancellationToken = default);
}
