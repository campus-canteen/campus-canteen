using CampusCanteen.Api.Common.Payments;
using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.IntegrationTests.Common.Payments;

/// <summary>
/// <see cref="StripePaymentProvider"/> on its own (D67), through Stripe's library against <see cref="TestStripeApi"/>: what
/// Stripe is sent, and each way it can fail.
/// </summary>
[Trait("Decision", "D67")]
public sealed class StripePaymentProviderTests
{
    private static readonly Guid Student = Guid.Parse("01a10000-0000-7000-8000-0000000000aa");
    private static readonly CardTopUp TopUp = new(Student, 50.50m);

    private readonly TestLogger<StripePaymentProvider> _logger = new();

    [Fact]
    public async Task Given_StripeAccepting_When_Starting_Then_ReturnsItsClientSecretWithOurPublishableKeyAndAsksForOneCardPaymentInRon()
    {
        await using var stripe = TestStripeApi.Accepting();

        var result = await Provider(stripe.Address).StartCheckoutAsync(TopUp);

        result.Value.Should().Be(new CardCheckout(TestStripeApi.ClientSecret, "pk_test_tests"));
        var (authorization, form) = stripe.Requests.Should().ContainSingle().Subject;
        authorization.Should().Be("Bearer sk_test_tests");
        // The whole form: the student is an id, never a name or an email.
        form.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["ui_mode"] = "elements",
            ["allowed_payment_method_types[0]"] = "card",
            ["adaptive_pricing[enabled]"] = "false",
            ["wallet_options[link][display]"] = "never",
            ["line_items[0][quantity]"] = "1",
            ["line_items[0][price_data][currency]"] = "ron",
            ["line_items[0][price_data][unit_amount]"] = "5050",
            ["line_items[0][price_data][product_data][name]"] = "CampusCanteen wallet",
            ["metadata[studentId]"] = Student.ToString(),
            ["metadata[amountBani]"] = "5050",
            ["return_url"] = "http://localhost:4200/wallet?topUp=done",
        });
    }

    [Fact]
    public async Task Given_TheKeyRefused_When_Starting_Then_UnavailableAndTheLogHasStripesCodesButNotTheKey()
    {
        await using var stripe = TestStripeApi.RefusingTheKey();

        var result = await Provider(stripe.Address).StartCheckoutAsync(TopUp);

        result.Error.Code.Should().Be("Payment.Unavailable");
        _logger.Messages.Should().ContainSingle().Which.Should()
            .Contain("Refused, 401 invalid_request_error api_key_invalid").And.NotContain("sk_test");
    }

    [Fact]
    public async Task Given_APageInsteadOfJson_When_Starting_Then_Unavailable()
    {
        await using var stripe = TestStripeApi.AnsweringWithAPage();

        var result = await Provider(stripe.Address).StartCheckoutAsync(TopUp);

        result.Error.Code.Should().Be("Payment.Unavailable");
        _logger.Messages.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_ASessionWithNoClientSecret_When_Starting_Then_Unavailable()
    {
        await using var stripe = TestStripeApi.WithNoClientSecret();

        var result = await Provider(stripe.Address).StartCheckoutAsync(TopUp);

        result.Error.Code.Should().Be("Payment.Unavailable");
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("NoClientSecret");
    }

    [Fact]
    public async Task Given_StripeSilent_When_Starting_Then_UnavailableAfterTheTimeout()
    {
        await using var stripe = TestStripeApi.Silent();

        var result = await Provider(stripe.Address, timeoutSeconds: 1).StartCheckoutAsync(TopUp);

        result.Error.Code.Should().Be("Payment.Unavailable");
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("Timeout, no answer within 1 s");
    }

    [Fact]
    public async Task Given_NobodyAnswering_When_Starting_Then_Unavailable()
    {
        string address;
        await using (var stripe = TestStripeApi.Accepting())
        {
            address = stripe.Address;
        }

        var result = await Provider(address).StartCheckoutAsync(TopUp);

        result.Error.Code.Should().Be("Payment.Unavailable");
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("Network");
    }

    [Fact]
    public async Task Given_TheCallerGone_When_Starting_Then_ItsOwnCancellationGetsThrough()
    {
        await using var stripe = TestStripeApi.Silent();
        using var caller = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        var start = () => Provider(stripe.Address).StartCheckoutAsync(TopUp, caller.Token);

        await start.Should().ThrowAsync<OperationCanceledException>();
    }

    private StripePaymentProvider Provider(string address, int timeoutSeconds = 15)
    {
        var options = new PaymentOptions
        {
            Mode = PaymentMode.Test,
            SecretKey = " sk_test_tests ",
            PublishableKey = " pk_test_tests ",
            WebhookSecret = StripeEvents.WebhookSecret,
            ReturnUrl = "http://localhost:4200/wallet",
            ApiBase = address + "/",
            TimeoutSeconds = timeoutSeconds,
        };
        return new(
            new OneClientFactory(), Options.Create(options),
            new StripeEventReader(TestClock.MondayMorning(), NullLogger<StripeEventReader>.Instance), _logger);
    }

    private sealed class OneClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
