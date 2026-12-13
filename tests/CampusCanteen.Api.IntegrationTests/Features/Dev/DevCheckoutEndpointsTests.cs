using CampusCanteen.Api.Features.Wallets.GetMyWallet;
using CampusCanteen.Api.Features.Wallets.StartCardTopUp;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CampusCanteen.Api.IntegrationTests.Features.Dev;

/// <summary>The fake provider's checkout page (D67): Development only, paid when opened, credited through the webhook's handler.</summary>
[Trait("Decision", "D67")]
public sealed class DevCheckoutEndpointsTests : IDisposable
{
    private readonly CanteenApiFactory _development = new((WebHostDefaults.EnvironmentKey, "Development"));

    [Fact]
    public async Task Given_ACheckoutOpened_When_TheBrowserOpensItTwice_Then_TheWalletHasTheMoneyOnceAndTheBrowserGoesBackToIt()
    {
        var student = await _development.CreateStudentAsync();
        using var browser = _development.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var started = await (await student.PostAsJsonAsync(ApiClientExtensions.CardTopUps, new StartCardTopUpRequest(50.50m)))
            .Content.ReadFromJsonAsync<StartCardTopUpResponse>();

        var response = await browser.GetAsync(started!.CheckoutUrl);
        var again = await browser.GetAsync(started.CheckoutUrl);

        started.CheckoutUrl.OriginalString.Should().StartWith("/api/v1/dev/checkout/cs_fake_");
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location.Should().Be(new Uri("http://localhost:4200/wallet?topUp=done"));
        again.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var wallet = await student.GetFromJsonAsync<GetMyWalletResponse>(ApiClientExtensions.MyWallet);
        wallet!.Balance.Should().Be(50.50m);
        wallet.Entries.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Kind = "TopUp", Amount = 50.50m, ByCard = true });
    }

    [Fact]
    public async Task Given_ACheckoutNobodyOpened_When_OpeningItsPage_Then_Returns404AndCreditsNothing()
    {
        using var browser = _development.CreateClient();

        var response = await browser.GetAsync("/api/v1/dev/checkout/cs_fake_unknown");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Dev.NoCheckout");
        (await _development.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_StripesTestModeInDevelopment_When_OpeningTheFakesPage_Then_TheRouteDoesNotExist()
    {
        using var factory = new CanteenApiFactory([(WebHostDefaults.EnvironmentKey, "Development"), .. StripeEvents.Settings()]);
        using var browser = factory.CreateClient();

        var response = await browser.GetAsync("/api/v1/dev/checkout/cs_fake_unknown");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Request.UnknownRoute");
    }

    public void Dispose() => _development.Dispose();
}
