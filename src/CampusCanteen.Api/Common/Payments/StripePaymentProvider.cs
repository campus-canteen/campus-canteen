using System.Globalization;

using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Options;

using Stripe;
using Stripe.Checkout;

namespace CampusCanteen.Api.Common.Payments;

/// <summary>
/// Stripe Checkout in test mode (D67): a checkout session for one card payment in RON, paid in Stripe's card
/// fields inside the wallet page (D81). Stripe is
/// told the amount and the student's id, never a name or an email. Opening it has <c>Stripe:TimeoutSeconds</c>; a refusal,
/// a network failure or the timeout is <c>Payment.Unavailable</c> (503), logged with Stripe's codes; never a key.
/// </summary>
public sealed partial class StripePaymentProvider(
    IHttpClientFactory httpClients, IOptions<PaymentOptions> options, StripeEventReader events, ILogger<StripePaymentProvider> logger)
    : IPaymentProvider
{
    /// <summary>The named <see cref="HttpClient"/> the adapter uses (registered by <see cref="PaymentSetup"/>).</summary>
    public const string HttpClientName = "stripe-api";

    public async Task<Result<CardCheckout>> StartCheckoutAsync(CardTopUp topUp, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(topUp);

        var settings = options.Value;

        // Network time, not the canteen's clock: the deadline runs on the machine's timer whatever TimeProvider says.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));
        try
        {
            var session = await Sessions(settings).CreateAsync(SessionFor(topUp, settings), cancellationToken: deadline.Token);
            if (!string.IsNullOrEmpty(session.ClientSecret))
            {
                return new CardCheckout(session.ClientSecret, settings.PublishableKey.Trim());
            }

            LogFailed(logger, "NoClientSecret", "the session has no client secret", null);
            return PaymentErrors.Unavailable;
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogFailed(logger, "Timeout", $"no answer within {settings.TimeoutSeconds} s", exception);
            return PaymentErrors.Unavailable;
        }
        catch (HttpRequestException exception)
        {
            // Stripe is outside the API, and its failure is expected: an exception becomes a Result here, as for email (D56).
            LogFailed(logger, "Network", exception.Message, exception);
            return PaymentErrors.Unavailable;
        }
        catch (StripeException exception)
        {
            // Stripe's codes only: its message for a refused key repeats part of the key.
            LogFailed(logger, "Refused", $"{(int)exception.HttpStatusCode} {exception.StripeError?.Type} {exception.StripeError?.Code}".Trim(), null);
            return PaymentErrors.Unavailable;
        }
    }

    public Result<PaymentEvent> ReadEvent(string payload, string? signature) =>
        events.Read(payload, signature, options.Value.WebhookSecret.Trim());

    // One try: the student is waiting, and can press the button again.
    private SessionService Sessions(PaymentOptions settings) =>
        new(new StripeClient(
            settings.SecretKey.Trim(),
            httpClient: new SystemNetHttpClient(httpClients.CreateClient(HttpClientName), maxNetworkRetries: 0, enableTelemetry: false),
            apiBase: settings.ApiBase.TrimEnd('/')));

    private static SessionCreateOptions SessionFor(CardTopUp topUp, PaymentOptions settings)
    {
        var bani = StripeEventReader.ToBani(topUp.Amount);
        return new SessionCreateOptions
        {
            Mode = "payment",
            UiMode = "elements",

            // A card is paid or refused at once, so a completed checkout is a paid one; and always in RON, whatever the card's country.
            AllowedPaymentMethodTypes = ["card"],
            AdaptivePricing = new SessionAdaptivePricingOptions { Enabled = false },
            WalletOptions = new SessionWalletOptionsOptions { Link = new SessionWalletOptionsLinkOptions { Display = "never" } },
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = StripeEventReader.Currency,
                        UnitAmount = bani,
                        ProductData = new SessionLineItemPriceDataProductDataOptions { Name = "CampusCanteen wallet" },
                    },
                },
            ],
            Metadata = new Dictionary<string, string>
            {
                [StripeEventReader.StudentIdKey] = topUp.StudentId.ToString(),
                [StripeEventReader.AmountKey] = bani.ToString(CultureInfo.InvariantCulture),
            },

            // Only a bank that must take the whole page for its check comes back through it; the rest stays in the dialog.
            ReturnUrl = settings.DoneUrl,
        };
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A Stripe checkout could not be opened: {Kind}, {Reply}.")]
    private static partial void LogFailed(ILogger logger, string kind, string reply, Exception? exception);
}
