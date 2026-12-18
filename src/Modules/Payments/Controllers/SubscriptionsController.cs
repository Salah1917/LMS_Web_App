using Lms.Modules.Payments.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Payments.Controllers;

/// <summary>Student subscription management.</summary>
[Route("api/subscriptions")]
[ApiController]
[Authorize]
public sealed class SubscriptionsController(IPaymentsApi payments) : ControllerBase
{
    private readonly IPaymentsApi _payments = payments;

    /// <summary>Create a subscription for a plan.</summary>
    [HttpPost]
    [ProducesResponseType<SubscriptionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SubscriptionResponse>> Subscribe(
        SubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _payments.SubscribeAsync(GetUserId(), request, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: PaymentsProblem.MapStatus(result.Error.Type),
                extensions: PaymentsProblem.Extensions(result.Error));
    }

    /// <summary>Get the current subscription.</summary>
    [HttpGet("me")]
    [ProducesResponseType<Contracts.CurrentSubscriptionResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Contracts.CurrentSubscriptionResponse?>> GetMySubscription(CancellationToken cancellationToken = default)
    {
        var result = await _payments.GetMySubscriptionAsync(GetUserId(), cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: PaymentsProblem.MapStatus(result.Error.Type));
    }

    /// <summary>Cancel the current subscription at period end.</summary>
    [HttpDelete("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelMySubscription(CancellationToken cancellationToken = default)
    {
        var result = await _payments.CancelMySubscriptionAsync(GetUserId(), cancellationToken);
        return result.IsSuccess
            ? Ok()
            : Problem(result.Error!.Description, statusCode: PaymentsProblem.MapStatus(result.Error.Type));
    }

    private Guid GetUserId() =>
        User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? id
            : throw new UnauthorizedAccessException();
}
