using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Payments.Controllers;

/// <summary>Public catalog of subscription plans.</summary>
[Route("api/plans")]
[ApiController]
public sealed class PlansController(IPaymentsApi payments) : ControllerBase
{
    private readonly IPaymentsApi _payments = payments;

    /// <summary>List active subscription plans.</summary>
    [HttpGet]
    [ProducesResponseType<Contracts.PlanResponse[]>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<Contracts.PlanResponse>>> GetPlans(CancellationToken cancellationToken = default)
    {
        var result = await _payments.GetPlansAsync(cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: PaymentsProblem.MapStatus(result.Error.Type));
    }
}
