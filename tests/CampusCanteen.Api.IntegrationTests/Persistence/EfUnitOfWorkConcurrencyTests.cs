using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// The hard rule without timing (README §9.3, step 1): two requests read the same stock before either saves; the
/// second save must lose with <c>Concurrency.Conflict</c>, and the database never sells a portion it does not have, nor
/// lets two transitions of one order both succeed.
/// </summary>
public sealed class EfUnitOfWorkConcurrencyTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private readonly IServiceScope _first;
    private readonly IServiceScope _second;

    public EfUnitOfWorkConcurrencyTests()
    {
        _first = _factory.Services.CreateScope();
        _second = _factory.Services.CreateScope();
    }

    [Fact]
    [Trait("Rule", "R4")]
    [Trait("Rule", "R5")]
    public async Task Given_TwoRequestsReadTheLastPortion_When_BothReserveIt_Then_TheSecondSaveConflictsAndNoneIsOversold()
    {
        var dishId = await PublishAsync(portions: 1, capacity: 20);
        var first = await MenuAsync(_first);
        var second = await MenuAsync(_second);
        first.ReservePortions(dishId, 1);
        second.ReservePortions(dishId, 1);
        var firstSave = await UnitOfWork(_first).SaveChangesAsync();

        var secondSave = await UnitOfWork(_second).SaveChangesAsync();

        firstSave.IsSuccess.Should().BeTrue();
        secondSave.Error.Code.Should().Be("Concurrency.Conflict");
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().SingleAsync())).PortionsLeft.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R3")]
    [Trait("Rule", "R5")]
    public async Task Given_TwoRequestsReadTheLastSlotPlace_When_BothBookIt_Then_TheSecondSaveConflictsAndTheSlotIsNotOverbooked()
    {
        await PublishAsync(portions: 10, capacity: 1);
        var first = await MenuAsync(_first);
        var second = await MenuAsync(_second);
        first.BookSlot(Noon);
        second.BookSlot(Noon);
        await UnitOfWork(_first).SaveChangesAsync();

        var secondSave = await UnitOfWork(_second).SaveChangesAsync();

        secondSave.Error.Code.Should().Be("Concurrency.Conflict");
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().AsNoTracking().SingleAsync())).Booked.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_ASaveThatLostTheLastPortion_When_ResettingAndReadingAgain_Then_TheMenuRefusesItAsSoldOut()
    {
        var dishId = await PublishAsync(portions: 1, capacity: 20);
        var first = await MenuAsync(_first);
        var second = await MenuAsync(_second);
        first.ReservePortions(dishId, 1);
        second.ReservePortions(dishId, 1);
        await UnitOfWork(_first).SaveChangesAsync();
        await UnitOfWork(_second).SaveChangesAsync();
        UnitOfWork(_second).Reset();
        var reread = await MenuAsync(_second);

        var retry = reread.ReservePortions(dishId, 1);

        retry.Error.Code.Should().Be("DailyMenu.SoldOut");
        reread.Entries.Single().PortionsLeft.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().SingleAsync())).PortionsLeft.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    [Trait("Rule", "R8")]
    public async Task Given_TwoRequestsReadOnePlacedOrder_When_OneCancelsAndTheOtherPicksItUp_Then_TheSecondSaveConflictsAndTheOrderKeepsTheFirstStatus()
    {
        var dish = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Monday, dish.Id);
        var placed = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, dish.Id);
        var clock = _first.ServiceProvider.GetRequiredService<CanteenClock>();
        var first = await OrderAsync(_first, placed.Id);
        var second = await OrderAsync(_second, placed.Id);
        first.Cancel(clock.UtcNow, clock.CutoffUtc(Monday));
        second.MarkPickedUp(clock.Today);
        var firstSave = await UnitOfWork(_first).SaveChangesAsync();

        var secondSave = await UnitOfWork(_second).SaveChangesAsync();

        firstSave.IsSuccess.Should().BeTrue();
        secondSave.Error.Code.Should().Be("Concurrency.Conflict");
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync())).Status.Should().Be(OrderStatus.Cancelled);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _first.Dispose();
        _second.Dispose();
        _factory.Dispose();
    }

    private static IUnitOfWork UnitOfWork(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

    /// <summary>The Monday menu as one request would load it: tracked by that scope's own <c>DbContext</c>.</summary>
    private static async Task<DailyMenu> MenuAsync(IServiceScope scope) =>
        (await scope.ServiceProvider.GetRequiredService<IDailyMenuRepository>().GetByDateAsync(Monday)).Value;

    /// <summary>The order as one request would load it: tracked by that scope's own <c>DbContext</c>.</summary>
    private static async Task<Order> OrderAsync(IServiceScope scope, Guid id) =>
        (await scope.ServiceProvider.GetRequiredService<IOrderRepository>().GetByIdAsync(id)).Value;

    private async Task<Guid> PublishAsync(int portions, int capacity)
    {
        var dish = await _manager.CreateMenuItemAsync("Tomato soup");
        var request = new PublishDailyMenuRequest(Monday, [new MenuEntryRequest(dish.Id, portions)], [ApiClientExtensions.Noon(capacity)]);
        (await _manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, request)).EnsureSuccessStatusCode();
        return dish.Id;
    }
}
