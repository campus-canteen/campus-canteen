using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Infrastructure.Persistence.Repositories;

using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfOrderRepository"/> on its own (teacher's review MIN-01, step F7): every method against the migrated
/// in-memory SQLite, the lines, the time read back as UTC, R11's active order and the order's <c>Version</c> (D14).
/// </summary>
public sealed class EfOrderRepositoryTests : IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime PlacedAtUtc = new(2026, 11, 2, 6, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime CutoffUtc = new(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);

    private readonly CanteenApiFactory _factory = new();
    private readonly Guid _student = Guid.CreateVersion7();

    [Fact]
    public async Task Given_ANewOrder_When_AddingAndSaving_Then_ItIsReadBackWithItsLinesAndUtcTime()
    {
        var dish = Guid.CreateVersion7();
        var order = Order(Monday, dish);

        var added = await InRepositoryAsync(async (orders, db) =>
        {
            var result = await orders.AddAsync(order);
            await db.SaveChangesAsync();
            return result;
        });

        added.Value.Should().BeSameAs(order);
        var stored = (await InRepositoryAsync((orders, _) => orders.GetByIdAsync(order.Id))).Value;
        stored.Lines.Should().ContainSingle().Which.MenuItemId.Should().Be(dish);
        stored.PlacedAtUtc.Should().Be(PlacedAtUtc);
        stored.PlacedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Given_AnOrderAlreadyStored_When_AddingItAgain_Then_ReturnsDuplicateId()
    {
        var order = await StoredAsync(Order(Monday, Guid.CreateVersion7()));

        var added = await InRepositoryAsync((orders, _) => orders.AddAsync(order));

        added.Error.Code.Should().Be("Order.DuplicateId");
    }

    [Fact]
    public async Task Given_AnUnknownId_When_GettingById_Then_ReturnsNotFound()
    {
        var unknown = Guid.CreateVersion7();

        var result = await InRepositoryAsync((orders, _) => orders.GetByIdAsync(unknown));

        result.Error.Code.Should().Be("Order.NotFound");
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_APlacedOrder_When_AskingForAnActiveOrderThatDayAndAnother_Then_OnlyThatDayHasOne()
    {
        await StoredAsync(Order(Monday, Guid.CreateVersion7()));

        var active = await InRepositoryAsync(async (orders, _) =>
            (sameDay: await orders.HasActiveOrderAsync(_student, Monday),
             otherDay: await orders.HasActiveOrderAsync(_student, Monday.AddDays(1)),
             otherStudent: await orders.HasActiveOrderAsync(Guid.CreateVersion7(), Monday)));

        active.sameDay.Should().BeTrue();
        active.otherDay.Should().BeFalse();
        active.otherStudent.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_ACancelledOrder_When_AskingForAnActiveOrderThatDay_Then_ThereIsNone()
    {
        var order = Order(Monday, Guid.CreateVersion7());
        order.Cancel(PlacedAtUtc.AddMinutes(5), CutoffUtc);
        await StoredAsync(order);

        var active = await InRepositoryAsync((orders, _) => orders.HasActiveOrderAsync(_student, Monday));

        active.Should().BeFalse();
    }

    [Fact]
    public async Task Given_ATrackedOrderNotChanged_When_Updating_Then_ItIsMarkedModifiedSoItsVersionIsChecked()
    {
        var order = await StoredAsync(Order(Monday, Guid.CreateVersion7()));

        var state = await InRepositoryAsync(async (orders, db) =>
        {
            var tracked = (await orders.GetByIdAsync(order.Id)).Value;
            await orders.UpdateAsync(tracked);
            return db.Entry(tracked).State;
        });

        state.Should().Be(EntityState.Modified);
    }

    [Fact]
    public async Task Given_AnOrderAddedInThisScope_When_Updating_Then_ItStaysAdded()
    {
        var order = Order(Monday, Guid.CreateVersion7());

        var updated = await InRepositoryAsync(async (orders, db) =>
        {
            await orders.AddAsync(order);
            return (result: await orders.UpdateAsync(order), state: db.Entry(order).State);
        });

        updated.result.Value.Should().BeSameAs(order);
        updated.state.Should().Be(EntityState.Added);
    }

    [Fact]
    public async Task Given_AStoredOrderReadInAnotherScope_When_Updating_Then_ItIsReturnedWithoutBeingAttached()
    {
        var order = await StoredAsync(Order(Monday, Guid.CreateVersion7()));

        var updated = await InRepositoryAsync(async (orders, db) => (result: await orders.UpdateAsync(order), state: db.Entry(order).State));

        // The contract (IOrderRepository) is for the tracked order a command read; an untracked one is only confirmed.
        updated.result.Value.Should().BeSameAs(order);
        updated.state.Should().Be(EntityState.Detached);
    }

    [Fact]
    public async Task Given_AnOrderNeverStored_When_Updating_Then_ReturnsNotFound()
    {
        var order = Order(Monday, Guid.CreateVersion7());

        var updated = await InRepositoryAsync((orders, _) => orders.UpdateAsync(order));

        updated.Error.Code.Should().Be("Order.NotFound");
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_TwoScopesChangingOneOrder_When_BothSave_Then_TheSecondIsAConcurrencyConflict()
    {
        var order = await StoredAsync(Order(Monday, Guid.CreateVersion7()));
        using var firstScope = _factory.Services.CreateScope();
        using var secondScope = _factory.Services.CreateScope();
        var first = firstScope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        var second = secondScope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        var firstOrders = new EfOrderRepository(first);
        var secondOrders = new EfOrderRepository(second);
        var firstOrder = (await firstOrders.GetByIdAsync(order.Id)).Value;
        var secondOrder = (await secondOrders.GetByIdAsync(order.Id)).Value;
        firstOrder.Cancel(PlacedAtUtc.AddMinutes(5), CutoffUtc);
        await firstOrders.UpdateAsync(firstOrder);
        await secondOrders.UpdateAsync(secondOrder);
        await new EfUnitOfWork(first).SaveChangesAsync();

        var secondSave = await new EfUnitOfWork(second).SaveChangesAsync();

        secondSave.Error.Should().Be(ConcurrencyErrors.Conflict);
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync())).Status.Should().Be(OrderStatus.Cancelled);
    }

    public void Dispose() => _factory.Dispose();

    private Order Order(DateOnly date, Guid dish) =>
        Domain.Orders.Order.Place(
            _student, date, PickupWindow.Create(new TimeOnly(12, 0), new TimeOnly(12, 15)).Value, PlacedAtUtc, [new NewOrderLine(dish, 1)]).Value;

    private Task<T> InRepositoryAsync<T>(Func<EfOrderRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfOrderRepository(db), db));

    private async Task<Order> StoredAsync(Order order)
    {
        await _factory.InDatabaseAsync(db =>
        {
            db.Orders.Add(order);
            return db.SaveChangesAsync();
        });
        return order;
    }
}
