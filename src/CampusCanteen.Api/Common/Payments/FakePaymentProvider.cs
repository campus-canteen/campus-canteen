using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Wallets;

using Stripe;

namespace CampusCanteen.Api.Common.Payments;

/// <summary>
/// Card payments without Stripe, in Development (D67), as the pickup folder stands in for email. Its checkout page is
/// <c>GET /api/v1/dev/checkout/{id}</c>, which succeeds at once: <see cref="Pay"/> writes the event Stripe would send,
/// signed with a secret made when the API starts, and it goes through the same webhook code as Stripe's.
/// </summary>
public sealed class FakePaymentProvider(StripeEventReader events, TimeProvider time) : IPaymentProvider
{
    public const string CheckoutPath = "/api/v1/dev/checkout/";

    private readonly string _secret = $"whsec_{RandomNumberGenerator.GetHexString(32, lowercase: true)}";
    private readonly ConcurrentDictionary<string, CardTopUp> _checkouts = new();

    public Task<Result<Uri>> StartCheckoutAsync(CardTopUp topUp, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(topUp);

        var sessionId = $"cs_fake_{RandomNumberGenerator.GetHexString(32, lowercase: true)}";
        _checkouts[sessionId] = topUp;
        return Task.FromResult<Result<Uri>>(new Uri(CheckoutPath + sessionId, UriKind.Relative));
    }

    public Result<PaymentEvent> ReadEvent(string payload, string? signature) => events.Read(payload, signature, _secret);

    /// <summary>The signed event of a paid checkout, or <c>null</c> when this API did not open it (or has restarted since).</summary>
    public SignedEvent? Pay(string sessionId)
    {
        if (!_checkouts.TryGetValue(sessionId, out var topUp))
        {
            return null;
        }

        var now = time.GetUtcNow().ToUnixTimeSeconds();
        var payload = CompletedEvent(sessionId, topUp, now);
        return new SignedEvent(payload, EventUtility.GenerateSignatureHeader(payload, _secret, now));
    }

    private static string CompletedEvent(string sessionId, CardTopUp topUp, long created)
    {
        var bani = StripeEventReader.ToBani(topUp.Amount);
        return JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["id"] = $"evt_fake_{Guid.CreateVersion7():N}",
            ["object"] = "event",
            ["api_version"] = StripeConfiguration.ApiVersion,
            ["created"] = created,
            ["livemode"] = false,
            ["type"] = EventTypes.CheckoutSessionCompleted,
            ["data"] = new Dictionary<string, object>
            {
                ["object"] = new Dictionary<string, object>
                {
                    ["id"] = sessionId,
                    ["object"] = "checkout.session",
                    ["livemode"] = false,
                    ["payment_status"] = StripeEventReader.Paid,
                    ["currency"] = StripeEventReader.Currency,
                    ["amount_total"] = bani,
                    ["metadata"] = new Dictionary<string, string>
                    {
                        [StripeEventReader.StudentIdKey] = topUp.StudentId.ToString(),
                        [StripeEventReader.AmountKey] = bani.ToString(CultureInfo.InvariantCulture),
                    },
                },
            },
        });
    }
}
