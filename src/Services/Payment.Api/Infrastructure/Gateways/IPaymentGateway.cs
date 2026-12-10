namespace Payment.Api.Infrastructure.Gateways;

/// <summary>
/// Contract for a payment provider. Handlers talk to this interface instead of Stripe, so another provider
/// can be added or the provider faked in tests.
/// </summary>
public interface IPaymentGateway
{
    string Name { get; }
    Task<GatewayIntentResult> CreateIntentAsync(
        decimal amount, string currency, string idempotencyKey,
        Dictionary<string, string> metadata, CancellationToken ct = default);
    Task<GatewayRefundResult> RefundAsync(
        string gatewayRef, decimal? amount, CancellationToken ct = default);
}

/// <summary>
/// What the provider returns when a payment is started: its reference, the secret the browser needs and the
/// status.
/// </summary>
public sealed record GatewayIntentResult(
    string GatewayRef, string ClientSecret, string Status);

/// <summary>
/// What the provider returns for a refund: its reference and status.
/// </summary>
public sealed record GatewayRefundResult(
    string RefundRef, string Status);