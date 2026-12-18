using Lms.Modules.Analytics.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Analytics.Controllers;

/// <summary>Admin-only platform analytics endpoints.</summary>
[Route("api/admin/analytics")]
[Authorize(Policy = "Admin")]
public sealed class AdminAnalyticsController(
    IAnalyticsApi analytics) : AnalyticsControllerBase
{
    /// <summary>
    /// Returns platform-wide stats: total users, active students (30 days),
    /// published courses, revenue, platform fees, top courses and instructors.
    /// Admins only; returns 403 for non-admins.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<AdminPlatformStatsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPlatformStats(
        CancellationToken cancellationToken = default)
    {
        var result = await analytics.GetAdminPlatformStatsAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }
}
