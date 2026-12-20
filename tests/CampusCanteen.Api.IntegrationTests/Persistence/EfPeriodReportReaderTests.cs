using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfPeriodReportReader"/> on its own (teacher's review MIN-01, step F4): the data is arranged through the API,
/// then the reader is called directly and every figure per day and per dish is pinned, with the SQL commands it sends.
/// The liked share is the handler's (thumbs up over ratings), so here it is the two counts.
/// </summary>
public sealed class EfPeriodReportReaderTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Wednesday = Monday.AddDays(2);

    // R29 set aside (D61): a student is turned away by asking for more portions than are left.
    private readonly CanteenApiFactory _factory = new(CanteenApiFactory.WholeDishShare);
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_APeriodWithNoMenu_When_Reading_Then_ReturnsEmptyListsAfterOneCommand()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Wednesday, soup.Id);

        var (report, commands) = await _factory.ReadAsync(db => new EfPeriodReportReader(db).GetAsync(Monday, Tuesday));

        report.Days.Should().BeEmpty();
        report.Dishes.Should().BeEmpty();
        commands.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R8")]
    [Trait("Rule", "R19")]
    [Trait("Rule", "R31")]
    [Trait("Rule", "R27")]
    public async Task Given_TwoDaysOfEveryStatusRefusalsAndRatings_When_Reading_Then_EveryFigurePerDayAndDish()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Monday, soup.Id, pasta.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);
        await _manager.PublishMenuAsync(Wednesday, soup.Id);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        var ana = await _factory.CreateStudentAsync();
        var bob = await _factory.CreateStudentAsync();
        var canceller = await _factory.CreateStudentAsync();
        var undone = await _factory.CreateStudentAsync();
        var waiting = await _factory.CreateStudentAsync();
        var anaMonday = await ana.PlaceOrderAsync(Monday, soup.Id);
        var bobMonday = await bob.PlaceOrderAsync(Monday, soup.Id);
        await canceller.CancelOrderAsync((await canceller.PlaceOrderAsync(Monday, soup.Id)).Id);
        var undoneMonday = await undone.PlaceOrderAsync(Monday, pasta.Id);
        // Turned away on Monday: 10 soups asked with 8 left.
        await (await _factory.CreateStudentAsync()).PostAsJsonAsync(ApiClientExtensions.Orders, Portions(Monday, soup.Id, 10));
        var anaTuesday = await ana.PlaceOrderAsync(Tuesday, soup.Id);
        await waiting.PlaceOrderAsync(Tuesday, soup.Id);
        var bobWednesday = await bob.PlaceOrderAsync(Wednesday, soup.Id);
        await counter.MarkPickedUpAsync(anaMonday.Id);
        await counter.MarkPickedUpAsync(bobMonday.Id);
        await counter.MarkPickedUpAsync(undoneMonday.Id);
        await ana.RateAsync(anaMonday.Id, (soup.Id, true));
        await bob.RateAsync(bobMonday.Id, (soup.Id, false));
        // A rated pickup undone and marked no-show: its rating no longer counts (Sprint 7 review, finding 2).
        await undone.RateAsync(undoneMonday.Id, (pasta.Id, true));
        await counter.UndoOrderMarkAsync(undoneMonday.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await counter.MarkNoShowAsync(undoneMonday.Id);
        _factory.Clock.Advance(TimeSpan.FromDays(1));
        await counter.MarkPickedUpAsync(anaTuesday.Id);
        await ana.RateAsync(anaTuesday.Id, (soup.Id, true));
        // Wednesday is outside the period: its order and rating are not counted.
        _factory.Clock.Advance(TimeSpan.FromDays(1));
        await counter.MarkPickedUpAsync(bobWednesday.Id);
        await bob.RateAsync(bobWednesday.Id, (soup.Id, false));

        var (report, commands) = await _factory.ReadAsync(db => new EfPeriodReportReader(db).GetAsync(Monday, Tuesday));

        report.Days.Should().Equal(
            new PeriodReportDay(Monday, Cooked: 20, Ordered: 3, PickedUp: 2, NoShow: 1, TurnedAway: 10, NoShowValue: 10m),
            new PeriodReportDay(Tuesday, Cooked: 10, Ordered: 2, PickedUp: 1, NoShow: 0, TurnedAway: 0, NoShowValue: 0m));
        report.Dishes.Should().Equal(
            new PeriodReportDish(pasta.Id, "Pasta", "Soup", DaysOnMenu: 1, Cooked: 10, Ordered: 1, PickedUp: 0, NoShow: 1, TurnedAway: 0, ThumbsUp: 0, Ratings: 0, NoShowValue: 10m),
            new PeriodReportDish(soup.Id, "Tomato soup", "Soup", DaysOnMenu: 2, Cooked: 20, Ordered: 4, PickedUp: 3, NoShow: 0, TurnedAway: 10, ThumbsUp: 2, Ratings: 3, NoShowValue: 0m));
        // Served dishes, demand, turned away, ratings: four (seven before step F4 read the days and the dishes apart).
        commands.Should().Be(4);
    }

    [Fact]
    [Trait("Rule", "R8")]
    public async Task Given_ADayWithAMenuAndNoOrders_When_Reading_Then_TheDayAndItsDishesCountZero()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Tuesday, soup.Id);

        var (report, _) = await _factory.ReadAsync(db => new EfPeriodReportReader(db).GetAsync(Monday, Wednesday));

        report.Days.Should().Equal(new PeriodReportDay(Tuesday, 10, 0, 0, 0, 0, 0m));
        report.Dishes.Should().Equal(new PeriodReportDish(soup.Id, "Tomato soup", "Soup", 1, 10, 0, 0, 0, 0, 0, 0, 0m));
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    private static PlaceOrderRequest Portions(DateOnly date, Guid dishId, int quantity) =>
        new(date, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dishId, quantity)]);

    public void Dispose() => _factory.Dispose();
}
