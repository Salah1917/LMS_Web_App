using Lms.Modules.Payments.Contracts;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Payments.Controllers;

/// <summary>Instructor earnings ledger.</summary>
[Route("api/instructor/earnings")]
[ApiController]
[Authorize]
public sealed class EarningsController(IPaymentsApi payments) : ControllerBase
{
    private readonly IPaymentsApi _payments = payments;

    /// <summary>Get an earnings summary, optionally filtered by date range.</summary>
    [HttpGet]
    [ProducesResponseType<Contracts.EarningsSummaryResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Contracts.EarningsSummaryResponse>> GetEarnings(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var result = await _payments.GetEarningsAsync(GetUserId(), from, to, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: PaymentsProblem.MapStatus(result.Error.Type));
    }

    /// <summary>List ledger transactions (paginated).</summary>
    [HttpGet("transactions")]
    [ProducesResponseType<PagedResult<LedgerTransactionResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<LedgerTransactionResponse>>> GetTransactions(
        [FromQuery] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _payments.GetLedgerTransactionsAsync(GetUserId(), page, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: PaymentsProblem.MapStatus(result.Error.Type));
    }

    private Guid GetUserId() =>
        User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? id
            : throw new UnauthorizedAccessException();
}
