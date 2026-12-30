using CampusCanteen.Api.Features.Wallets.GetMyWallet;
using CampusCanteen.Api.Features.Wallets.StartCardTopUp;

using Microsoft.AspNetCore.Hosting;

namespace CampusCanteen.Api.IntegrationTests.Features.Dev;

/// <summary>The fake provider's checkout (D67, D81): Development only, paid with one call, credited through the webhook's handler.</summary>
[Trait("Decision", "D67")]
public sealed class DevCheckoutEndpointsTests : IDisposable
{
    private readonly CanteenApiFactory _development = new((WebHostDefaults.EnvironmentKey, "Development"));

    [Fact]
    public async Task Given_ACheckoutOpened_When_PayingItTwice_Then_Returns204AndTheWalletHasTheMoneyOnce()
    {
        var student = await _development.CreateStudentAsync();
        using var browser = _development.CreateClient();
        var started = await (await student.PostAsJsonAsync(ApiClientExtensions.CardTopUps, new StartCardTopUpRequest(50.50m)))
            .Content.ReadFromJsonAsync<StartCardTopUpResponse>();

        var response = await browser.PostAsync($"/api/v1/dev/checkout/{started!.ClientSecret}", null);
        var again = await browser.PostAsync($"/api/v1/dev/checkout/{started.ClientSecret}", null);

        started.ClientSecret.Should().StartWith("cs_fake_");
        started.PublishableKey.Should().BeNull();
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        again.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var wallet = await student.GetFromJsonAsync<GetMyWalletResponse>(ApiClientExtensions.MyWallet);
        wallet!.Balance.Should().Be(50.50m);
        wallet.Entries.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Kind = "TopUp", Amount = 50.50m, ByCard = true });
    }

    [Fact]
    public async Task Given_ACheckoutNobodyOpened_When_PayingIt_Then_Returns404AndCreditsNothing()
    {
        using var browser = _development.CreateClient();

        var response = await browser.PostAsync("/api/v1/dev/checkout/cs_fake_unknown", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Dev.NoCheckout");
        (await _development.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_StripesTestModeInDevelopment_When_PayingTheFakesCheckout_Then_TheRouteDoesNotExist()
    {
        using var factory = new CanteenApiFactory([(WebHostDefaults.EnvironmentKey, "Development"), .. StripeEvents.Settings()]);
        using var browser = factory.CreateClient();

        var response = await browser.PostAsync("/api/v1/dev/checkout/cs_fake_unknown", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Request.UnknownRoute");
    }

    public void Dispose() => _development.Dispose();
}
