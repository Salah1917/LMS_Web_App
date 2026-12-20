using Lms.Modules.Certificates.Data;
using Lms.Modules.Certificates.Domain;
using Lms.Modules.Certificates.Contracts;
using Lms.Modules.Certificates.Services;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Certificates.Services;

/// <summary>
/// Application facade for certificates. Issues one certificate per user/course when a
/// course completes, snapshots display metadata, stores the PDF reference and publishes
/// <see cref="CertificateIssued"/>. Downloads are owner-only and short-lived.
/// </summary>
public sealed class CertificatesManager(
    ICertificateRepository repository,
    ICertificateMetadataProvider metadataProvider,
    ICertificatePdfGenerator pdfGenerator,
    ICertificateStorage storage,
    ICertificateRequiredQuizzes requiredQuizzes,
    IPublisher publisher,
    IClock clock,
    ILogger<CertificatesManager> logger) : ICertificatesApi
{
    private readonly ILogger<CertificatesManager> _logger = logger;
    public async Task<Result<IReadOnlyList<CertificateResponse>>> GetMyCertificatesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Fail<IReadOnlyList<CertificateResponse>>("user_id_required", "A user id is required.");
        }

        var certificates = await repository.GetByUserAsync(userId, cancellationToken);
        _logger.LogInformation("Retrieved {Count} certificates for user {UserId}", certificates.Count, userId);
        return Success<IReadOnlyList<CertificateResponse>>(certificates.Select(Map).ToList());
    }

    public async Task<Result<CertificateDownloadResponse>> GetDownloadAsync(
        Guid userId,
        Guid certificateId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Fail<CertificateDownloadResponse>("user_id_required", "A user id is required.");
        }

        var certificate = await repository.FindByIdAsync(certificateId, cancellationToken);
        if (certificate is null)
        {
            return Fail<CertificateDownloadResponse>(
                "certificate_not_found",
                "The certificate was not found.",
                ErrorType.NotFound);
        }

        if (certificate.UserId != userId)
        {
            return Fail<CertificateDownloadResponse>(
                "not_certificate_owner",
                "You do not own this certificate.",
                ErrorType.Forbidden);
        }

        var signedUrl = await storage.CreateDownloadUrlAsync(
            certificate.PdfStorageKey,
            TimeSpan.FromMinutes(15),
            cancellationToken);

        return Success(new CertificateDownloadResponse(certificate.Id, signedUrl.Url, signedUrl.ExpiresAt));
    }

    public async Task<Result<CertificateVerificationResponse>> VerifyAsync(
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(verificationCode))
        {
            return Success(new CertificateVerificationResponse(false, null, null, null));
        }

        var certificate = await repository.FindByVerificationCodeAsync(
            verificationCode.Trim().ToUpperInvariant(),
            cancellationToken);

        if (certificate is null)
        {
            return Success(new CertificateVerificationResponse(false, null, null, null));
        }

        return Success(new CertificateVerificationResponse(
            true,
            certificate.StudentName,
            certificate.CourseTitle,
            certificate.IssuedAt));
    }

    /// <summary>
    /// Idempotently issues a certificate for a completed course. Returns the existing
    /// certificate when one already exists.
    /// </summary>
    public async Task<Result<Certificate>> IssueForCourseCompletedAsync(
        CourseCompleted notification,
        CancellationToken cancellationToken = default)
    {
        var required = await requiredQuizzes.EnsureRequiredQuizzesPassedAsync(
            notification.UserId,
            notification.CourseId,
            notification.OccurredAt,
            cancellationToken);
        if (!required.IsSuccess)
        {
            return Result<Certificate>.Failure(required.Error!);
        }

        var existing = await repository.FindByUserAndCourseAsync(
            notification.UserId,
            notification.CourseId,
            cancellationToken);
        if (existing is not null)
        {
            return Success(existing);
        }

        var metadata = await metadataProvider.GetAsync(
            notification.UserId,
            notification.CourseId,
            cancellationToken);
        if (!metadata.IsSuccess)
        {
            return Result<Certificate>.Failure(metadata.Error!);
        }

        var certificateId = Guid.NewGuid();
        var storageKey = $"certificates/{notification.UserId:N}/{notification.CourseId:N}/{certificateId:N}.pdf";
        var issuedAt = clock.UtcNow;
        var verificationCode = CertificateCodes.Generate(Certificate.CodeLength);
        var pdfRequest = new CertificatePdfRequest(
            certificateId,
            notification.UserId,
            notification.CourseId,
            metadata.Value.StudentName,
            metadata.Value.CourseTitle,
            metadata.Value.InstructorName,
            notification.ProgressPercent,
            notification.OccurredAt,
            issuedAt,
            verificationCode);

        var pdf = await pdfGenerator.GenerateAsync(pdfRequest, cancellationToken);
        await storage.SavePdfAsync(storageKey, pdf, cancellationToken);

        var certificate = Certificate.Issue(
            notification.UserId,
            notification.CourseId,
            metadata.Value.StudentName,
            metadata.Value.CourseTitle,
            metadata.Value.InstructorName,
            notification.ProgressPercent,
            notification.OccurredAt,
            issuedAt,
            verificationCode,
            storageKey,
            "application/pdf",
            clock);

        if (!certificate.IsSuccess)
        {
            return certificate;
        }

        await repository.AddAsync(certificate.Value, cancellationToken);
        await publisher.Publish(
            new CertificateIssued(
                certificate.Value.Id,
                notification.UserId,
                notification.CourseId,
                certificate.Value.VerificationCode,
                issuedAt),
            cancellationToken);

        return Success(certificate.Value);
    }

    private static CertificateResponse Map(Certificate certificate) =>
        new(
            certificate.Id,
            certificate.StudentName,
            certificate.CourseTitle,
            certificate.InstructorName,
            certificate.CompletionPercent,
            certificate.CompletedAt,
            certificate.IssuedAt,
            certificate.VerificationCode);

    private static Result<T> Fail<T>(Error error) => Result<T>.Failure(error);

    private static Result<T> Fail<T>(string code, string description, ErrorType type = ErrorType.Failure) =>
        Result<T>.Failure(new Error(code, description, type));

    private static Result<T> Success<T>(T value) => Result<T>.Success(value);
}