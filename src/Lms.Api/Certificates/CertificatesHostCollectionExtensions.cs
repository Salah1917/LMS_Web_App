using Lms.Modules.Certificates.Data;
using Lms.Modules.Certificates.Services;
using Lms.Modules.Courses.Data;
using Lms.Modules.Users;
using Lms.SharedKernel.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Api.Certificates;

/// <summary>
/// Resolves certificate display metadata from Courses/Users through public seams
/// and their DbContexts. Certificates itself never references those modules.
/// </summary>
internal sealed class CertificateMetadataAdapter(CoursesDbContext courses, IUsersApi users) : ICertificateMetadataProvider
{
    public async Task<Result<CertificateMetadata>> GetAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var course = await courses.Courses
            .AsNoTracking()
            .Where(candidate => candidate.Id == courseId)
            .Select(candidate => new { candidate.Title, candidate.InstructorId })
            .FirstOrDefaultAsync(cancellationToken);

        if (course is null)
        {
            return Result<CertificateMetadata>.Failure(
                new Error("course_not_found", "The course was not found.", ErrorType.NotFound));
        }

        var student = await users.GetUserProfileAsync(userId, cancellationToken);
        if (!student.IsSuccess)
        {
            return Result<CertificateMetadata>.Failure(student.Error!);
        }

        var instructor = await users.GetPublicInstructorAsync(course.InstructorId, cancellationToken);
        if (!instructor.IsSuccess)
        {
            return Result<CertificateMetadata>.Failure(instructor.Error!);
        }

        return Result<CertificateMetadata>.Success(
            new CertificateMetadata(student.Value.FullName, course.Title, instructor.Value.FullName));
    }
}

/// <summary>
/// Replaces Certificates's in-memory metadata stub with the real cross-module
/// adapter. Call once from the host after registering all modules.
/// </summary>
public static class CertificatesHostCollectionExtensions
{
    public static IServiceCollection AddCertificatesIntegration(this IServiceCollection services)
    {
        services.RemoveAll<ICertificateMetadataProvider>();
        services.AddScoped<ICertificateMetadataProvider, CertificateMetadataAdapter>();

        return services;
    }
}