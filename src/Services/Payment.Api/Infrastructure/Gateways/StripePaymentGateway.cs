using Microsoft.Extensions.Options;
using Payment.Api.Options;
using Stripe;

namespace Payment.Api.Infrastructure.Gateways;

/// <summary>
/// Stripe implementation of the payment gateway. Card details never touch this server: Stripe collects them
/// in the browser and this class only creates intents and refunds.
/// </summary>
public sealed class StripePaymentGateway : IPaymentGateway
{
    private readonly StripeOptions _opts;
    private readonly ILogger<StripePaymentGateway> _log;

    public StripePaymentGateway(IOptions<StripeOptions> opts, ILogger<StripePaymentGateway> log)
    {
        _opts = opts.Value;
        _log = log;
        // The Stripe SDK keeps its API key in a static setting, so this applies to the whole process.
        StripeConfiguration.ApiKey = _opts.SecretKey;
    }

    public string Name
    {
        get
        {
            return "stripe";
        }
    }

    /// <summary>
    /// Creates a Stripe payment intent. Stripe's idempotency key is passed through so a retried request
    /// cannot create a second charge.
    /// </summary>
    public async Task<GatewayIntentResult> CreateIntentAsync(
        decimal amount, string currency, string idempotencyKey,
        Dictionary<string, string> metadata, CancellationToken ct = default)
    {
        var options = new PaymentIntentCreateOptions
        {
            // Stripe works in the smallest currency unit (cents), not decimals.
            Amount = (long)(amount * 100),   // Stripe uses minor units
            Currency = currency,
            Metadata = metadata,
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
            {
                Enabled = true
            }
        };

        var service = new PaymentIntentService();
        var requestOptions = new RequestOptions { IdempotencyKey = idempotencyKey };
        var intent = await service.CreateAsync(options, requestOptions, ct);

        return new GatewayIntentResult(intent.Id, intent.ClientSecret, intent.Status);
    }

    /// <summary>
    /// Refunds a payment through Stripe. An empty amount means refund everything.
    /// </summary>
    public async Task<GatewayRefundResult> RefundAsync(
        string gatewayRef, decimal? amount, CancellationToken ct = default)
    {
        var options = new RefundCreateOptions
        {
            PaymentIntent = gatewayRef,
            Amount = amount.HasValue ? (long)(amount.Value * 100) : null
        };
        var service = new RefundService();
        var refund = await service.CreateAsync(options, cancellationToken: ct);
        return new GatewayRefundResult(refund.Id, refund.Status);
    }
}