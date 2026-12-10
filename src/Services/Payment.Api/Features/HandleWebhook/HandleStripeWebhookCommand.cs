using MediatR;

namespace Payment.Api.Features.HandleWebhook;

/// <summary>
/// Internal command created from a verified Stripe event: which payment (gateway reference) and whether it
/// succeeded.
/// </summary>
public sealed record HandleStripeWebhookCommand( string EventType, string GatewayRef, bool Success, string? FailureReason)
    : IRequest;