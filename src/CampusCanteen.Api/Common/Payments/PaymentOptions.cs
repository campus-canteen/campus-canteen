namespace CampusCanteen.Api.Common.Payments;

/// <summary>Who takes the card payments of a top-up (D67). There is no mode for real money.</summary>
public enum PaymentMode
{
    /// <summary>Nobody: a card top-up answers <c>Payment.Unavailable</c>; what <c>appsettings.json</c> asks for.</summary>
    Off,

    /// <summary>A checkout of our own, with no card, that always succeeds; Development only, as the pickup folder is for email.</summary>
    Fake,

    /// <summary>Stripe Checkout in Stripe's test mode, with test cards only; the <c>http-stripe</c> profile.</summary>
    Test,
}

/// <summary>
/// The <c>Stripe</c> section (D67). The secret and publishable keys are in the shared secrets (D76), the webhook secret in each
/// person's user secrets. Checked at startup (<see cref="Problems"/>).
/// </summary>
public sealed class PaymentOptions
{
    public const string SectionName = "Stripe";

    private const string PublishableTestKey = "pk_test_";

    private static readonly string[] LiveKeys = ["sk_live_", "rk_live_"];
    private static readonly string[] TestKeys = ["sk_test_", "rk_test_"];

    public PaymentMode Mode { get; init; } = PaymentMode.Off;

    /// <summary>Stripe's secret test key (<c>sk_test_…</c>, or a restricted <c>rk_test_…</c>).</summary>
    public string SecretKey { get; init; } = "";

    /// <summary>Stripe's publishable test key (<c>pk_test_…</c>), which the browser's card fields need (D81). Not a secret.</summary>
    public string PublishableKey { get; init; } = "";

    /// <summary>What Stripe signs its events with (<c>whsec_…</c>; <c>stripe listen</c> prints it).</summary>
    public string WebhookSecret { get; init; } = "";

    /// <summary>The UI's wallet page, where a bank's check that takes the whole page comes back to. Never taken from the request.</summary>
    public string ReturnUrl { get; init; } = "";

    /// <summary>How long opening a checkout may take before it is <c>Payment.Unavailable</c>.</summary>
    public int TimeoutSeconds { get; init; } = 15;

    /// <summary>Stripe's address, a setting only so the tests can answer for Stripe.</summary>
    public string ApiBase { get; init; } = "https://api.stripe.com";

    /// <summary>The wallet page after a payment that left it.</summary>
    public string DoneUrl => $"{ReturnUrl}?topUp=done";

    /// <summary>
    /// What stops these settings from being used, one sentence each naming the setting and never its value. A live key is
    /// refused whatever the mode: this project never takes real money (D67).
    /// </summary>
    public IReadOnlyList<string> Problems()
    {
        var problems = new List<string>();
        if (StartsWithAny(SecretKey, LiveKeys))
        {
            problems.Add("Stripe:SecretKey is a live key. This project takes no real money: use a test key (sk_test_..., D67).");
        }

        if (StartsWithAny(PublishableKey, "pk_live_"))
        {
            problems.Add("Stripe:PublishableKey is a live key. This project takes no real money: use a test key (pk_test_..., D67).");
        }

        problems.AddRange(Mode switch
        {
            PaymentMode.Off or PaymentMode.Fake => [],
            PaymentMode.Test => [.. KeyProblems(), .. ReturnUrlProblems(), .. ServerProblems()],
            _ => ["Stripe:Mode must be Off, Fake or Test."],
        });
        return problems;
    }

    private IEnumerable<string> KeyProblems()
    {
        const string Shared = " (run the API with tools/with-secrets.sh, README §17)";
        const string Own = " (put your own in user secrets, README §17)";
        if (string.IsNullOrWhiteSpace(SecretKey))
        {
            yield return "Stripe:SecretKey is missing" + Shared + ".";
        }
        else if (!StartsWithAny(SecretKey, TestKeys) && !StartsWithAny(SecretKey, LiveKeys))
        {
            yield return "Stripe:SecretKey is not a secret test key (sk_test_...)" + Shared + ".";
        }

        if (!StartsWithAny(PublishableKey, PublishableTestKey, "pk_live_"))
        {
            yield return "Stripe:PublishableKey is missing or is not a publishable test key (pk_test_...)" + Shared + ".";
        }

        if (!StartsWithAny(WebhookSecret, "whsec_"))
        {
            yield return "Stripe:WebhookSecret is missing or is not a webhook secret (whsec_...)" + Own + ".";
        }
    }

    private IEnumerable<string> ReturnUrlProblems()
    {
        if (!IsWebAddress(ReturnUrl))
        {
            yield return "Stripe:ReturnUrl must be the absolute http(s) address of the UI's wallet page.";
        }
    }

    private IEnumerable<string> ServerProblems()
    {
        if (!IsWebAddress(ApiBase))
        {
            yield return "Stripe:ApiBase must be an absolute http(s) address.";
        }

        if (TimeoutSeconds <= 0)
        {
            yield return "Stripe:TimeoutSeconds must be more than 0.";
        }
    }

    private static bool StartsWithAny(string value, params string[] prefixes) =>
        Array.Exists(prefixes, prefix => value.Trim().StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    private static bool IsWebAddress(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
