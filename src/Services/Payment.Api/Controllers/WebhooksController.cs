using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Payment.Api.Features.HandleWebhook;
using Payment.Api.Options;
using Stripe;

namespace Payment.Api.Controllers;

/// <summary>
/// Receives asynchronous notifications from Stripe about payment results. A payment is only final once Stripe
/// says so, so this endpoint, not the browser, is what marks invoices as paid.
/// </summary>
[ApiController]
[Route("api/payments/webhooks")]
public class WebhooksController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly StripeOptions _opts;
    private readonly ILogger<WebhooksController> _log;

    public WebhooksController(
        IMediator mediator, IOptions<StripeOptions> opts, ILogger<WebhooksController> log)
    {
        (_mediator, _opts, _log) = (mediator, opts.Value, log);
    }

    /// <summary>
    /// Stripe calls this endpoint without a login, so it is anonymous. Trust comes from verifying Stripe's
    /// signature on the raw body instead.
    /// </summary>
    [HttpPost("stripe")]
    [AllowAnonymous]
    public async Task<IActionResult> Stripe(CancellationToken ct)
    {
        // Read the raw body: Stripe's signature is computed over the exact bytes, so the body must not be
        // parsed first.
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync(ct);
        var signature = Request.Headers["Stripe-Signature"].FirstOrDefault();

        Event stripeEvent;
        try
        {
            // Verifies the Stripe signature with the webhook secret. This proves the call really came from
            // Stripe and not from someone faking a 'payment succeeded' message.
            stripeEvent = EventUtility.ConstructEvent(json, signature, _opts.WebhookSecret);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Invalid Stripe webhook signature");
            return BadRequest();
        }

        string? gatewayRef = stripeEvent.Data.Object switch
        {
            PaymentIntent pi => pi.Id,
            _ => null
        };

        // Event types we do not handle still get a 200, otherwise Stripe keeps retrying them.
        if (gatewayRef is null) return Ok();

        await _mediator.Send(new HandleStripeWebhookCommand(
            stripeEvent.Type,
            gatewayRef,
            Success: stripeEvent.Type == "payment_intent.succeeded",
            FailureReason: null), ct);

        return Ok();
    }
}