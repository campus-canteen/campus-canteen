using CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.IntegrationTests.Features.Wallets.ConfirmCardTopUp;

/// <summary>Route 47 over HTTP (D67): Stripe's signed events, with no cookie, crediting the ledger once per checkout.</summary>
[Trait("Decision", "D67")]
public sealed class ConfirmCardTopUpEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new(StripeEvents.Settings());
    private HttpClient _stripe = null!;
    private Guid _studentId;

    [Fact]
    public async Task Given_ASignedPaidCheckout_When_StripeSendsIt_Then_Returns200AndTheLedgerHasTheCardsTopUp()
    {
        var response = await SendAsync(StripeEvents.Completed(_studentId));

        (await OutcomeAsync(response)).Should().Be("Credited");
        var entry = await _factory.InDatabaseAsync(db => db.Wallets.AsNoTracking().SelectMany(wallet => wallet.Entries).SingleAsync());
        entry.Kind.Should().Be(WalletEntryKind.TopUp);
        entry.Amount.Should().Be(50m);
        entry.Reference.Should().Be("card:cs_test_1");
        entry.ByAccountId.Should().BeNull();
        (await _factory.BalanceAsync(_studentId)).Should().Be(50m);
    }

    [Fact]
    public async Task Given_TheSameEventTwiceAndAnotherCheckout_When_StripeSendsThem_Then_EachCheckoutIsCreditedOnce()
    {
        await SendAsync(StripeEvents.Completed(_studentId));

        var again = await SendAsync(StripeEvents.Completed(_studentId));
        var another = await SendAsync(StripeEvents.Completed(_studentId, "cs_test_2"));

        (await OutcomeAsync(again)).Should().Be("AlreadyCredited");
        (await OutcomeAsync(another)).Should().Be("Credited");
        (await _factory.BalanceAsync(_studentId)).Should().Be(100m);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("t=1,v1=abc")]
    public async Task Given_NoSignatureOrAWrongOne_When_AnyonePosts_Then_Returns400AndCreditsNothing(string? signature)
    {
        var response = await _stripe.PostStripeEventAsync(StripeEvents.Completed(_studentId), signature);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Payment.InvalidSignature");
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_ACheckoutThisApiDidNotOpenOrOfNoStudent_When_StripeSendsIt_Then_Returns200IgnoredAndCreditsNothing()
    {
        var elsewhere = await SendAsync(StripeEvents.Completed(_studentId, change: session => session["metadata"] = null));
        var nobody = await SendAsync(StripeEvents.Completed(Guid.CreateVersion7()));

        (await OutcomeAsync(elsewhere)).Should().Be("Ignored");
        (await OutcomeAsync(nobody)).Should().Be("Ignored");
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _stripe = _factory.CreateClient();
        _studentId = await (await _factory.CreateStudentAsync()).AccountIdAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _stripe.Dispose();
        _factory.Dispose();
    }

    private static async Task<string> OutcomeAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ConfirmCardTopUpResponse>())!.Outcome;
    }

    private Task<HttpResponseMessage> SendAsync(string payload) =>
        _stripe.PostStripeEventAsync(payload, StripeEvents.Sign(payload, _factory.Clock.GetUtcNow()));
}
