using Lms.Modules.Certificates.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Certificates.Controllers;

/// <summary>Certificate list, owner-only PDF download and public verification endpoints.</summary>
[Route("api/certificates")]
public sealed class CertificatesController(ICertificatesApi certificates) : CertificatesControllerBase
{
    /// <summary>Lists the current learner's certificates, newest first.</summary>
    [HttpGet("me")]
    [ProducesResponseType<IReadOnlyList<CertificateResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyCertificates(CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await certificates.GetMyCertificatesAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    /// <summary>Returns a 15-minute signed URL for an owned certificate PDF.</summary>
    [HttpGet("{certificateId:guid}/download")]
    [ProducesResponseType<CertificateDownloadResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(
        Guid certificateId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await certificates.GetDownloadAsync(userId, certificateId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    /// <summary>Publicly verifies a certificate code; unknown codes return valid:false.</summary>
    [HttpGet("verify/{verificationCode}")]
    [AllowAnonymous]
    [ProducesResponseType<CertificateVerificationResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Verify(
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        var result = await certificates.VerifyAsync(verificationCode, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }
}