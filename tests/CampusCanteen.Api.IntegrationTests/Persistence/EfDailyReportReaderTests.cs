using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfDailyReportReader"/> on its own (teacher's review MIN-01, step F4): the data is arranged through the API,
/// then the reader is called directly and every figure it returns is pinned, with the SQL commands it sends.
/// </summary>
public sealed class EfDailyReportReaderTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    // R29 set aside (D61): a student is turned away by asking for more portions than are left.
    private readonly CanteenApiFactory _factory = new(CanteenApiFactory.WholeDishShare);
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_NoMenuForTheDate_When_Reading_Then_ReturnsNotFoundAfterOneCommand()
    {
        var (report, commands) = await _factory.ReadAsync(db => new EfDailyReportReader(db).GetAsync(Monday));

        report.Error.Code.Should().Be("DailyMenu.NotFound");
        commands.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R8")]
    [Trait("Rule", "R19")]
    public async Task Given_EveryOrderStatusACancelAndRefusals_When_Reading_Then_EveryFigurePerDishAndSlot()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        var menu = await _manager.PublishMenuAsync(Monday, soup.Id, pasta.Id);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        var pickedUp = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        var canceller = await _factory.CreateStudentAsync();
        var cancelled = await canceller.PlaceOrderAsync(Monday, soup.Id);
        await canceller.CancelOrderAsync(cancelled.Id);
        var noShow = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, pasta.Id);
        // Turned away: 10 soups asked with 8 left.
        await (await _factory.CreateStudentAsync()).PostAsJsonAsync(ApiClientExtensions.Orders, Portions(Monday, soup.Id, 10));
        // Refused 10 pastas with 9 left, then ordered one: not turned away, since the student got the dish (R19).
        var latecomer = await _factory.CreateStudentAsync();
        await latecomer.PostAsJsonAsync(ApiClientExtensions.Orders, Portions(Monday, pasta.Id, 10));
        await latecomer.PlaceOrderAsync(Monday, pasta.Id);
        await counter.MarkPickedUpAsync(pickedUp.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await counter.MarkNoShowAsync(noShow.Id);

        var (report, commands) = await _factory.ReadAsync(db => new EfDailyReportReader(db).GetAsync(Monday));

        report.Value.MenuId.Should().Be(menu.Id);
        report.Value.Date.Should().Be(Monday);
        report.Value.Dishes.Should().Equal(
            new DailyReportDish(pasta.Id, "Pasta", 10, 8, ToCollect: 1, PickedUp: 0, NoShow: 1, TurnedAway: 0, NoShowValue: 10m),
            new DailyReportDish(soup.Id, "Tomato soup", 10, 8, ToCollect: 1, PickedUp: 1, NoShow: 0, TurnedAway: 10, NoShowValue: 0m));
        report.Value.Slots.Should().Equal(new DailyReportSlot(new TimeOnly(12, 0), new TimeOnly(12, 15), 20, 4));
        commands.Should().Be(3);
    }

    [Fact]
    public async Task Given_OnlyCancelledOrders_When_Reading_Then_EveryDishShowsNothingOrdered()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var student = await _factory.CreateStudentAsync();
        var order = await student.PlaceOrderAsync(Monday, soup.Id);
        await student.CancelOrderAsync(order.Id);

        var (report, _) = await _factory.ReadAsync(db => new EfDailyReportReader(db).GetAsync(Monday));

        report.Value.Dishes.Should().Equal(new DailyReportDish(soup.Id, "Tomato soup", 10, 10, 0, 0, 0, 0, 0m));
        report.Value.Slots.Should().Equal(new DailyReportSlot(new TimeOnly(12, 0), new TimeOnly(12, 15), 20, 0));
    }

    [Fact]
    [Trait("Rule", "R32")]
    public async Task Given_ADishsPriceChangedAfterItsNoShowsWereOrdered_When_Reading_Then_TheNoShowValueKeepsTheOrderingTimePrices()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup", 12.50m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        var twoPortions = await (await _factory.CreateStudentAsync()).PostAsJsonAsync(ApiClientExtensions.Orders, Portions(Monday, soup.Id, 2));
        var order = await twoPortions.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{soup.Id}", new UpdateMenuItemRequest("Tomato soup", "Soup", 20m, null));
        var later = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await counter.MarkNoShowAsync(order!.Id);
        await counter.MarkNoShowAsync(later.Id);

        var (report, _) = await _factory.ReadAsync(db => new EfDailyReportReader(db).GetAsync(Monday));

        // 2 × 12.50 at the old price, 1 × 20 at the new one.
        report.Value.Dishes.Should().Equal(new DailyReportDish(soup.Id, "Tomato soup", 10, 7, 0, 0, NoShow: 3, 0, NoShowValue: 45m));
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    private static PlaceOrderRequest Portions(DateOnly date, Guid dishId, int quantity) =>
        new(date, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dishId, quantity)]);

    public void Dispose() => _factory.Dispose();
}
