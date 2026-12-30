using CampusCanteen.Api.Features.Wallets.StartCardTopUp;

namespace CampusCanteen.Api.IntegrationTests.Features.Wallets.StartCardTopUp;

/// <summary>Route 46 over HTTP (D67): a checkout for the signed-in student; nothing is stored or credited by it.</summary>
[Trait("Decision", "D67")]
public sealed class StartCardTopUpEndpointTests
{
    [Fact]
    public async Task Given_StripesTestMode_When_Starting_Then_Returns200WithWhatStripesCardFieldsNeedForTheSignedInStudentAndStoresNothing()
    {
        await using var stripe = TestStripeApi.Accepting();
        using var factory = new CanteenApiFactory(StripeEvents.Settings(stripe.Address));
        var student = await factory.CreateStudentAsync();

        var response = await student.PostAsJsonAsync(ApiClientExtensions.CardTopUps, new StartCardTopUpRequest(50m));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<StartCardTopUpResponse>()).Should().Be(new StartCardTopUpResponse(TestStripeApi.ClientSecret, "pk_test_tests"));
        stripe.Requests.Single().Form["metadata[studentId]"].Should().Be((await student.AccountIdAsync()).ToString());
        (await factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnAmountBelowTheCardsRange_When_Starting_Then_Returns400AndAsksStripeNothing()
    {
        await using var stripe = TestStripeApi.Accepting();
        using var factory = new CanteenApiFactory(StripeEvents.Settings(stripe.Address));
        var student = await factory.CreateStudentAsync();

        var response = await student.PostAsJsonAsync(ApiClientExtensions.CardTopUps, new StartCardTopUpRequest(9.99m));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Wallet.InvalidTopUp");
        stripe.Requests.Should().BeEmpty();
        (await factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_PaymentsOff_When_Starting_Then_Returns503AndStoresNothing()
    {
        using var factory = new CanteenApiFactory();
        var student = await factory.CreateStudentAsync();

        var response = await student.PostAsJsonAsync(ApiClientExtensions.CardTopUps, new StartCardTopUpRequest(50m));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.ReadProblemCodeAsync()).Should().Be("Payment.Unavailable");
        (await factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData("Off", "sk_live_tests", "is a live key")]
    [InlineData("Test", "", "Stripe:SecretKey is missing")]
    [InlineData("Fake", "", "Development only")]
    public void Given_SettingsThatMustNotRun_When_Starting_Then_TheApiDoesNotStart(string mode, string key, string problem)
    {
        using var factory = new CanteenApiFactory(
            ("Stripe:Mode", mode), ("Stripe:SecretKey", key), ("Stripe:WebhookSecret", "whsec_tests"), ("Stripe:ReturnUrl", "http://localhost:4200/wallet"));

        var start = () => factory.CreateClient();

        start.Should().Throw<Exception>().Which.ToString().Should().Contain(problem).And.NotContain("sk_live_tests");
    }
}
