namespace Lms.Modules.Certificates.Services;

/// <summary>
/// Generates the certificate PDF. Production can swap in a queue/job backend or
/// a PDF library without changing issuance or controllers.
/// </summary>
public interface ICertificatePdfGenerator
{
    Task<byte[]> GenerateAsync(CertificatePdfRequest request, CancellationToken cancellationToken = default);
}