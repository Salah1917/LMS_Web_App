using Lms.Modules.Payments.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Payments.Controllers;

/// <summary>Course checkout: creates a payment intent or enrolls directly for zero-amount coupons.</summary>
[Route("api/payments/checkout")]
[ApiController]
[Authorize]
public sealed class CheckoutController(IPaymentsApi payments) : ControllerBase
{
    private readonly IPaymentsApi _payments = payments;

    /// <summary>Create a checkout payment intent for a course.</summary>
    [HttpPost]
    [ProducesResponseType<Contracts.CheckoutResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<Contracts.CheckoutResponse>> Checkout(
        CheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _payments.CheckoutAsync(GetUserId(), request, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: PaymentsProblem.MapStatus(result.Error.Type),
                extensions: PaymentsProblem.Extensions(result.Error));
    }

    private Guid GetUserId() =>
        User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? id
            : throw new UnauthorizedAccessException();
}
