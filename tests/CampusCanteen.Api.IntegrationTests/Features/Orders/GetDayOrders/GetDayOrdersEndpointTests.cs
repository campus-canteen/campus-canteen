using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.Orders.GetDayOrders;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.GetDayOrders;

public sealed class GetDayOrdersEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly TimeOnly Noon = new(12, 0);
    private static readonly TimeOnly QuarterPast = new(12, 15);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _counter = null!;

    [Fact]
    [Trait("Rule", "R16")]
    public async Task Given_OrdersInTwoWindowsAndOnTwoDays_When_ReadingOneDay_Then_Returns200ByWindowThenNameWithoutCancelledOrOtherDays()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta", 12.5m);
        await PublishTwoWindowsAsync(Monday, soup.Id, pasta.Id);
        await PublishTwoWindowsAsync(Tuesday, soup.Id, pasta.Id);
        var zoe = await StudentNamedAsync("Zoe Ilie (SYNTHETIC)");
        var ana = await StudentNamedAsync("Ana Pop (SYNTHETIC)");
        var bob = await StudentNamedAsync("Bob Rusu (SYNTHETIC)");
        var cid = await StudentNamedAsync("Cid Toma (SYNTHETIC)");
        var bobOrder = await PlaceAsync(bob, Monday, Noon, pasta.Id);
        var zoeOrder = await PlaceAsync(zoe, Monday, QuarterPast, soup.Id);
        await _factory.FundWalletAsync(await ana.AccountIdAsync(), 30m);
        var anaOrder = await PlaceAsync(ana, Monday, QuarterPast, "Wallet", soup.Id, pasta.Id);
        var cancelled = await PlaceAsync(cid, Monday, Noon, soup.Id);
        (await cid.CancelOrderAsync(cancelled.Id)).EnsureSuccessStatusCode();
        await PlaceAsync(zoe, Tuesday, Noon, soup.Id);
        (await _counter.MarkPickedUpAsync(bobOrder.Id)).EnsureSuccessStatusCode();

        var response = await _counter.GetAsync(DayOrders(Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDayOrdersResponse>();
        body!.Date.Should().Be(Monday);
        body.Items.Select(item => (item.Id, item.StudentName, item.PickupStart, item.PickupEnd, item.Status)).Should().Equal(
            (bobOrder.Id, "Bob Rusu (SYNTHETIC)", Noon, QuarterPast, "PickedUp"),
            (anaOrder.Id, "Ana Pop (SYNTHETIC)", QuarterPast, new TimeOnly(12, 30), "Placed"),
            (zoeOrder.Id, "Zoe Ilie (SYNTHETIC)", QuarterPast, new TimeOnly(12, 30), "Placed"));
        // An order's lines are created in one millisecond, where v7 ids do not keep their order: compare as a set.
        body.Items[1].Lines.Should().BeEquivalentTo([
            new GetDayOrdersLineResponse(soup.Id, "Tomato soup", 1, 10m),
            new GetDayOrdersLineResponse(pasta.Id, "Pasta", 1, 12.5m)]);
        body.Items.Select(item => (item.Payment, item.Total)).Should().Equal(
            ("AtCounter", 12.5m),
            ("Wallet", 22.5m),
            ("AtCounter", 10m));
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(order => order.MenuDate == Monday && order.Status != OrderStatus.Cancelled)))
            .Should().Be(body.Items.Count);
    }

    [Fact]
    public async Task Given_NoOrdersThatDay_When_Reading_Then_Returns200WithAnEmptyList()
    {
        var response = await _counter.GetAsync(DayOrders(Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDayOrdersResponse>();
        body!.Items.Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData("", "Order.MenuDateRequired")]
    [InlineData("?date=2026-13-45", "Request.Malformed")]
    public async Task Given_NoUsableDate_When_Reading_Then_Returns400WithItsCode(string queryString, string expectedCode)
    {
        var response = await _counter.GetAsync(ApiClientExtensions.Orders + queryString);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(expectedCode);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }

    private static string DayOrders(DateOnly date) => $"{ApiClientExtensions.Orders}?date={date:yyyy-MM-dd}";

    private async Task PublishTwoWindowsAsync(DateOnly date, params Guid[] dishIds)
    {
        var request = new PublishDailyMenuRequest(
            date,
            [.. dishIds.Select(id => new MenuEntryRequest(id, 10))],
            [new PickupSlotRequest(Noon, QuarterPast, 20), new PickupSlotRequest(QuarterPast, new TimeOnly(12, 30), 20)]);
        (await _manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, request)).EnsureSuccessStatusCode();
    }

    /// <summary>A student registered with <paramref name="name"/> (the names decide the order inside a window), signed in.</summary>
    private async Task<HttpClient> StudentNamedAsync(string name)
    {
        var email = $"student-{Guid.CreateVersion7():N}@info.uaic.ro";
        var client = _factory.CreateClient();
        await _factory.RegisterStudentAsync(client, email, name);
        (await client.SignInAsync(email, CanteenApiFactory.TestPassword)).EnsureSuccessStatusCode();
        return client;
    }

    private static Task<PlaceOrderResponse> PlaceAsync(HttpClient student, DateOnly date, TimeOnly pickup, params Guid[] dishIds) =>
        PlaceAsync(student, date, pickup, null, dishIds);

    private static async Task<PlaceOrderResponse> PlaceAsync(
        HttpClient student,
        DateOnly date,
        TimeOnly pickup,
        string? payment,
        params Guid[] dishIds)
    {
        var request = new PlaceOrderRequest(date, pickup, [.. dishIds.Select(id => new PlaceOrderLineRequest(id, 1))], Payment: payment);
        var response = await student.PostAsJsonAsync(ApiClientExtensions.Orders, request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PlaceOrderResponse>())!;
    }
}
