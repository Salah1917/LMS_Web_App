using System.Text;
using Lms.Modules.Payments.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Lms.Modules.Payments.Controllers;

/// <summary>Stripe webhook endpoint. Signature verification is the source of truth.</summary>
[Route("api/payments/webhook")]
[ApiController]
public sealed class WebhookController(
    IPaymentsApi payments,
    IWebhookSignatureVerifier verifier,
    IOptions<Payments.Services.PaymentsOptions> options) : ControllerBase
{
    private readonly IPaymentsApi _payments = payments;
    private readonly IWebhookSignatureVerifier _verifier = verifier;
    private readonly Payments.Services.PaymentsOptions _options = options.Value;

    /// <summary>Receive a payment gateway webhook event.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync();

        var signature = Request.Headers["Stripe-Signature"].FirstOrDefault() ?? string.Empty;
        if (!_verifier.Verify(payload, signature, _options.WebhookSecret))
        {
            return StatusCode(StatusCodes.Status400BadRequest, new { error = "invalid_signature" });
        }

        string? eventId = null;
        string? type = null;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(payload);
            if (doc.RootElement.TryGetProperty("event_id", out var ei))
            {
                eventId = ei.GetString();
            }
            if (doc.RootElement.TryGetProperty("type", out var t))
            {
                type = t.GetString();
            }
        }
        catch { }

        if (string.IsNullOrWhiteSpace(eventId) || string.IsNullOrWhiteSpace(type))
        {
            return StatusCode(StatusCodes.Status400BadRequest, new { error = "invalid_payload" });
        }

        var result = await _payments.ProcessWebhookAsync(
            eventId,
            type,
            Encoding.UTF8.GetBytes(payload),
            signature,
            cancellationToken);

        return result.IsSuccess
            ? Ok(new { event_id = result.Value.EventId, processed = result.Value.Processed, duplicate = result.Value.Duplicate })
            : StatusCode(StatusCodes.Status400BadRequest, new { error = result.Error!.Code });
    }
}
