using Lms.Modules.Certificates.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Certificates;

/// <summary>
/// Public facade for the Certificates module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/application/infrastructure types stay private.
/// </summary>
public interface ICertificatesApi
{
    /// <summary>Lists the current learner's certificates, newest first.</summary>
    Task<Result<IReadOnlyList<CertificateResponse>>> GetMyCertificatesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>Returns a short-lived signed PDF URL for an owned certificate.</summary>
    Task<Result<CertificateDownloadResponse>> GetDownloadAsync(
        Guid userId,
        Guid certificateId,
        CancellationToken cancellationToken = default);

    /// <summary>Publicly verifies a certificate code. Unknown codes return <c>valid: false</c>.</summary>
    Task<Result<CertificateVerificationResponse>> VerifyAsync(
        string verificationCode,
        CancellationToken cancellationToken = default);
}