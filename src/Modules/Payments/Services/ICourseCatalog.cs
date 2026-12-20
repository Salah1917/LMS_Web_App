namespace Lms.Modules.Payments.Services;

/// <summary>
/// Clean seam over the Courses module for checkout pricing. No direct project
/// or table reference is taken; the host adapter can source this from
/// <c>ICoursesApi</c> later.
/// </summary>
public interface ICourseCatalog
{
    Task<CoursePriceInfo?> GetAsync(Guid courseId, CancellationToken cancellationToken = default);
}
