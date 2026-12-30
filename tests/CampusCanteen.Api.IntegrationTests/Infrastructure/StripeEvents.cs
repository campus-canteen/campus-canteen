using System.Text;
using System.Text.Json.Nodes;

using Stripe;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Events as Stripe sends them (D67), signed with a secret of the tests. <see cref="Completed"/> is a paid 50 RON checkout of
/// this API; a test changes one field to get each odd one.
/// </summary>
public static class StripeEvents
{
    public const string WebhookSecret = "whsec_tests";

    /// <summary>The API's settings for Stripe's test mode against <paramref name="apiBase"/> (by default an address nobody answers).</summary>
    public static (string, string)[] Settings(string apiBase = "http://127.0.0.1:9") =>
    [
        ("Stripe:Mode", "Test"),
        ("Stripe:SecretKey", "sk_test_tests"),
        ("Stripe:PublishableKey", "pk_test_tests"),
        ("Stripe:WebhookSecret", WebhookSecret),
        ("Stripe:ReturnUrl", "http://localhost:4200/wallet"),
        ("Stripe:ApiBase", apiBase),
    ];

    /// <param name="change">Edits the checkout session before it is written.</param>
    public static string Completed(Guid studentId, string sessionId = "cs_test_1", Action<JsonObject>? change = null)
    {
        var session = new JsonObject
        {
            ["id"] = sessionId,
            ["object"] = "checkout.session",
            ["livemode"] = false,
            ["payment_status"] = "paid",
            ["currency"] = "ron",
            ["amount_total"] = 5000,
            ["metadata"] = new JsonObject { ["studentId"] = studentId.ToString(), ["amountBani"] = "5000" },
        };
        change?.Invoke(session);
        return Event("checkout.session.completed", session);
    }

    public static string Event(string type, JsonObject data) => new JsonObject
    {
        ["id"] = "evt_1",
        ["object"] = "event",
        // Not the library's own version: an account keeps the one it was made with.
        ["api_version"] = "2024-06-20",
        ["created"] = 1,
        ["livemode"] = false,
        ["type"] = type,
        ["data"] = new JsonObject { ["object"] = data },
    }.ToJsonString();

    public static string Sign(string payload, DateTimeOffset at, string secret = WebhookSecret) =>
        EventUtility.GenerateSignatureHeader(payload, secret, at.ToUnixTimeSeconds());

    /// <summary>Posts the event to the webhook as Stripe does; no signature leaves the header out.</summary>
    public static async Task<HttpResponseMessage> PostStripeEventAsync(this HttpClient client, string payload, string? signature)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, ApiClientExtensions.StripeWebhook)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        if (signature is not null)
        {
            request.Headers.TryAddWithoutValidation("Stripe-Signature", signature);
        }

        return await client.SendAsync(request);
    }
}
