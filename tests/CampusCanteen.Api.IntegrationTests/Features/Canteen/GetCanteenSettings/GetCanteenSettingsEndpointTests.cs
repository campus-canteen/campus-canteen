using CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

namespace CampusCanteen.Api.IntegrationTests.Features.Canteen.GetCanteenSettings;

public sealed class GetCanteenSettingsEndpointTests : IDisposable
{
    private const string Route = "/api/v1/canteen/settings";

    private readonly CanteenApiFactory _factory;
    private readonly HttpClient _client;

    public GetCanteenSettingsEndpointTests()
    {
        _factory = new CanteenApiFactory();
        _client = _factory.CreateClient();
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_MondayMorning_When_GettingSettings_Then_Returns200WithTheCutoffAndTodayOpenAndStoresNothing()
    {
        var response = await _client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetCanteenSettingsResponse>()).Should()
            .Be(new GetCanteenSettingsResponse("Europe/Bucharest", new TimeOnly(10, 0), new DateOnly(2026, 11, 2), false));
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_CutoffConfiguredAt9_When_GettingSettingsAt930_Then_Returns200WithTodayClosed()
    {
        using var factory = new CanteenApiFactory(("Canteen:OrderCutoffLocal", "09:00"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetCanteenSettingsResponse>();
        body!.OrderCutoffLocal.Should().Be(new TimeOnly(9, 0));
        body.TodayOrdersClosed.Should().BeTrue();
        (await factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_TheRoute_When_PostingToIt_Then_Returns405MethodNotAllowed()
    {
        var response = await _client.PostAsync(Route, null);

        response.StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
        (await response.ReadProblemCodeAsync()).Should().Be("Request.MethodNotAllowed");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
