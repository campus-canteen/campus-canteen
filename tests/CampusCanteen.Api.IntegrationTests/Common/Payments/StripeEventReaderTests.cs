using System.Text.Json.Nodes;

using CampusCanteen.Api.Common.Payments;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.IntegrationTests.Common.Payments;

/// <summary><see cref="StripeEventReader"/> on its own (D67): the signature, its age, and which signed events are money of ours.</summary>
[Trait("Decision", "D67")]
public sealed class StripeEventReaderTests
{
    private static readonly Guid Student = Guid.Parse("01a10000-0000-7000-8000-0000000000aa");

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly TestLogger<StripeEventReader> _logger = new();

    public static TheoryData<string, string> NotOurs() => new()
    {
        { "livemode", "true" },
        { "payment_status", "\"unpaid\"" },
        { "currency", "\"eur\"" },
        { "amount_total", "4999" },
        { "metadata", "null" },
        { "metadata", "{}" },
        { "metadata", "{\"studentId\":\"x\",\"amountBani\":\"5000\"}" },
        { "metadata", $"{{\"studentId\":\"{Student}\",\"amountBani\":\"50.00\"}}" },
        { "metadata", $"{{\"studentId\":\"{Student}\",\"amountBani\":\"0\"}}" },
    };

    [Fact]
    public void Given_ASignedPaidCheckout_When_Reading_Then_GivesTheStudentTheAmountAndTheSession()
    {
        var payload = StripeEvents.Completed(Student);

        var result = Read(payload, StripeEvents.Sign(payload, _clock.GetUtcNow()));

        result.Value.TopUp.Should().Be(new PaidTopUp("cs_test_1", Student, 50m));
        _logger.Messages.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("t=,v1=")]
    [InlineData("t=abc,v1=def")]
    [InlineData("t=99999999999999999999999,v1=def")]
    [InlineData("v1=def")]
    [InlineData("t=1")]
    [InlineData("=,=,,")]
    public void Given_ASignatureThatIsNone_When_Reading_Then_InvalidSignature(string? signature)
    {
        var result = Read(StripeEvents.Completed(Student), signature);

        result.Error.Code.Should().Be("Payment.InvalidSignature");
    }

    [Fact]
    public void Given_AnotherSecretOrAChangedBody_When_Reading_Then_InvalidSignature()
    {
        var payload = StripeEvents.Completed(Student);
        var signature = StripeEvents.Sign(payload, _clock.GetUtcNow());

        var otherSecret = Read(payload, StripeEvents.Sign(payload, _clock.GetUtcNow(), "whsec_other"));
        var changed = Read(payload.Replace("5000", "50000", StringComparison.Ordinal), signature);

        otherSecret.Error.Code.Should().Be("Payment.InvalidSignature");
        changed.Error.Code.Should().Be("Payment.InvalidSignature");
    }

    [Theory]
    [InlineData(300, true)]
    [InlineData(301, false)]
    public void Given_ASignatureOfSomeAge_When_Reading_Then_FiveMinutesIsTheMost(int seconds, bool accepted)
    {
        var payload = StripeEvents.Completed(Student);
        var signature = StripeEvents.Sign(payload, _clock.GetUtcNow());
        _clock.Advance(TimeSpan.FromSeconds(seconds));

        Read(payload, signature).IsSuccess.Should().Be(accepted);
    }

    [Theory]
    [MemberData(nameof(NotOurs))]
    public void Given_ASignedCheckoutThatIsNotOurs_When_Reading_Then_NothingToCreditAndTheLogSaysWhy(string field, string json)
    {
        var payload = StripeEvents.Completed(Student, change: session => session[field] = JsonNode.Parse(json));

        var result = Read(payload, StripeEvents.Sign(payload, _clock.GetUtcNow()));

        result.Value.TopUp.Should().BeNull();
        _logger.Messages.Should().ContainSingle().Which.Should().StartWith("Checkout cs_test_1 was not credited");
    }

    [Fact]
    public void Given_AnotherKindOfEvent_When_Reading_Then_NothingToCreditAndNothingLogged()
    {
        var payload = StripeEvents.Event("payment_intent.succeeded", new JsonObject { ["id"] = "pi_1", ["object"] = "payment_intent" });

        var result = Read(payload, StripeEvents.Sign(payload, _clock.GetUtcNow()));

        result.Value.Should().Be(PaymentEvent.NothingToCredit);
        _logger.Messages.Should().BeEmpty();
    }

    private Result<PaymentEvent> Read(string payload, string? signature) =>
        new StripeEventReader(_clock, _logger).Read(payload, signature, StripeEvents.WebhookSecret);
}
