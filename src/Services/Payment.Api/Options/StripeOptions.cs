namespace Payment.Api.Options;

/// <summary>
/// Stripe settings from configuration: secret and publishable keys, the webhook signing secret and the
/// currency. Keys must come from user-secrets or environment variables, never from source control.
/// </summary>
public class StripeOptions
{
    public string SecretKey { get; set; } = default!;
    public string PublishableKey { get; set; } = default!;
    public string WebhookSecret { get; set; } = default!;
    public string Currency { get; set; } = "usd";
}