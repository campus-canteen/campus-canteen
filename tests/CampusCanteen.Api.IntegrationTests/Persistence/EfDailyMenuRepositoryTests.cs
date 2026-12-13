using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Infrastructure.Persistence.Repositories;

using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfDailyMenuRepository"/> on its own (teacher's review MIN-01, step F7): every method against the migrated
/// in-memory SQLite, the menu's dishes and slots included, its date range, the cascade on delete and the
/// <c>Version</c> token of a dish (D14, R5).
/// </summary>
public sealed class EfDailyMenuRepositoryTests : IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();

    [Fact]
    public async Task Given_ANewMenu_When_Adding_Then_ItIsSavedWithItsDishesAndSlots()
    {
        var dish = await DishAsync();
        var menu = Menu(Monday, dish.Id);

        var added = await InRepositoryAsync(async (menus, db) =>
        {
            var result = await menus.AddAsync(menu);
            await db.SaveChangesAsync();
            return result;
        });

        added.Value.Should().BeSameAs(menu);
        var stored = await InRepositoryAsync((menus, _) => menus.GetByIdAsync(menu.Id));
        stored.Value.Entries.Should().ContainSingle().Which.PortionsTotal.Should().Be(10);
        stored.Value.Slots.Should().ContainSingle().Which.Capacity.Should().Be(20);
    }

    [Fact]
    public async Task Given_AMenuAlreadyStored_When_AddingItAgain_Then_ReturnsDuplicateId()
    {
        var menu = await StoredAsync(Monday);

        var added = await InRepositoryAsync((menus, _) => menus.AddAsync(menu));

        added.Error.Code.Should().Be("DailyMenu.DuplicateId");
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_AMenuOnTheDate_When_AddingAnotherForIt_Then_ReturnsAlreadyPublishedAndAddsNothing()
    {
        var first = await StoredAsync(Monday);

        var added = await InRepositoryAsync((menus, _) => menus.AddAsync(Menu(Monday, first.Entries.Single().MenuItemId)));

        added.Error.Code.Should().Be("DailyMenu.AlreadyPublished");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_AnUnknownId_When_GettingById_Then_ReturnsNotFound()
    {
        var unknown = Guid.CreateVersion7();

        var result = await InRepositoryAsync((menus, _) => menus.GetByIdAsync(unknown));

        result.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    public async Task Given_AStoredMenu_When_GettingByItsDate_Then_ReturnsItTrackedWithItsChildren()
    {
        var menu = await StoredAsync(Monday);

        var found = await InRepositoryAsync(async (menus, db) =>
        {
            var result = await menus.GetByDateAsync(Monday);
            return (result, state: db.Entry(result.Value).State);
        });

        found.result.Value.Id.Should().Be(menu.Id);
        found.result.Value.Entries.Should().ContainSingle();
        found.state.Should().Be(EntityState.Unchanged);
    }

    [Fact]
    public async Task Given_NoMenuOnADate_When_GettingByDate_Then_ReturnsNotFound()
    {
        await StoredAsync(Monday);

        var result = await InRepositoryAsync((menus, _) => menus.GetByDateAsync(Monday.AddDays(1)));

        result.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    public async Task Given_MenusOnThreeDays_When_GettingAllWithNoRange_Then_ReturnsEveryOneByDate()
    {
        await StoredOnAsync(Monday.AddDays(2), Monday, Monday.AddDays(1));

        var all = await InRepositoryAsync((menus, _) => menus.GetAllAsync());

        all.Select(menu => menu.Date).Should().Equal(Monday, Monday.AddDays(1), Monday.AddDays(2));
    }

    [Theory]
    [InlineData(1, null, new[] { 1, 2 })]
    [InlineData(null, 1, new[] { 0, 1 })]
    [InlineData(1, 1, new[] { 1 })]
    public async Task Given_MenusOnThreeDays_When_GettingARange_Then_ReturnsTheDaysInsideItUntracked(int? fromDay, int? toDay, int[] expectedDays)
    {
        await StoredOnAsync(Monday, Monday.AddDays(1), Monday.AddDays(2));
        DateOnly? from = fromDay is { } f ? Monday.AddDays(f) : null;
        DateOnly? to = toDay is { } t ? Monday.AddDays(t) : null;

        var found = await InRepositoryAsync(async (menus, db) => (list: await menus.GetAllAsync(from, to), tracked: db.ChangeTracker.Entries().Count()));

        found.list.Select(menu => menu.Date).Should().Equal(expectedDays.Select(day => Monday.AddDays(day)));
        found.tracked.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R13")]
    public async Task Given_ADishOnAMenuAndOneNot_When_AskingWhetherEachIsUsed_Then_OnlyTheFirstIs()
    {
        var menu = await StoredAsync(Monday);
        var unused = await DishAsync("Rice");

        var used = await InRepositoryAsync(async (menus, _) =>
            (onMenu: await menus.IsMenuItemUsedAsync(menu.Entries.Single().MenuItemId), off: await menus.IsMenuItemUsedAsync(unused.Id)));

        used.onMenu.Should().BeTrue();
        used.off.Should().BeFalse();
    }

    [Fact]
    public async Task Given_ATrackedMenu_When_ReservingUpdatingAndSaving_Then_ThePortionsAreStored()
    {
        var menu = await StoredAsync(Monday);
        var dishId = menu.Entries.Single().MenuItemId;

        var updated = await InRepositoryAsync(async (menus, db) =>
        {
            var tracked = (await menus.GetByIdAsync(menu.Id)).Value;
            tracked.ReservePortions(dishId, 3);
            var result = await menus.UpdateAsync(tracked);
            await db.SaveChangesAsync();
            return result;
        });

        updated.IsSuccess.Should().BeTrue();
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().SingleAsync())).PortionsLeft.Should().Be(7);
    }

    [Fact]
    public async Task Given_AMenuReadInAnotherScope_When_Updating_Then_ItIsAttached()
    {
        var menu = await StoredAsync(Monday);

        var updated = await InRepositoryAsync(async (menus, db) => (result: await menus.UpdateAsync(menu), state: db.Entry(menu).State));

        updated.result.Value.Should().BeSameAs(menu);
        updated.state.Should().Be(EntityState.Modified);
    }

    [Fact]
    public async Task Given_AMenuNeverStored_When_Updating_Then_ReturnsNotFound()
    {
        var dish = await DishAsync();
        var menu = Menu(Monday, dish.Id);

        var updated = await InRepositoryAsync((menus, _) => menus.UpdateAsync(menu));

        updated.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_TwoScopesReservingTheSameDish_When_BothSave_Then_TheSecondIsAConcurrencyConflict()
    {
        var menu = await StoredAsync(Monday);
        var dishId = menu.Entries.Single().MenuItemId;
        using var firstScope = _factory.Services.CreateScope();
        using var secondScope = _factory.Services.CreateScope();
        var first = Context(firstScope);
        var second = Context(secondScope);
        (await new EfDailyMenuRepository(first).GetByIdAsync(menu.Id)).Value.ReservePortions(dishId, 1);
        (await new EfDailyMenuRepository(second).GetByIdAsync(menu.Id)).Value.ReservePortions(dishId, 1);
        await new EfUnitOfWork(first).SaveChangesAsync();

        var secondSave = await new EfUnitOfWork(second).SaveChangesAsync();

        secondSave.Error.Should().Be(ConcurrencyErrors.Conflict);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().SingleAsync())).PortionsLeft.Should().Be(9);
    }

    [Fact]
    public async Task Given_AStoredMenu_When_DeletingAndSaving_Then_ItsDishesAndSlotsGoWithIt()
    {
        var menu = await StoredAsync(Monday);

        var deleted = await InRepositoryAsync(async (menus, db) =>
        {
            var result = await menus.DeleteAsync(menu.Id);
            await db.SaveChangesAsync();
            return result;
        });

        deleted.IsSuccess.Should().BeTrue();
        (await _factory.InDatabaseAsync(async db =>
            await db.DailyMenus.CountAsync() + await db.Set<DailyMenuEntry>().CountAsync() + await db.Set<PickupSlot>().CountAsync()))
            .Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownId_When_Deleting_Then_ReturnsNotFound()
    {
        await StoredAsync(Monday);

        var deleted = await InRepositoryAsync((menus, _) => menus.DeleteAsync(Guid.CreateVersion7()));

        deleted.Error.Code.Should().Be("DailyMenu.NotFound");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    public void Dispose() => _factory.Dispose();

    private static DailyMenu Menu(DateOnly date, Guid dishId) =>
        DailyMenu.Publish(date, [new NewMenuEntry(dishId, 10)], [new NewPickupSlot(new TimeOnly(12, 0), new TimeOnly(12, 15), 20)], Monday).Value;

    private static CampusCanteenDbContext Context(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();

    private Task<T> InRepositoryAsync<T>(Func<EfDailyMenuRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfDailyMenuRepository(db), db));

    private async Task<MenuItem> DishAsync(string name = "Tomato soup")
    {
        var dish = MenuItem.Create(name, "Soup", Price.Create(12.50m).Value).Value;
        await _factory.InDatabaseAsync(db =>
        {
            db.MenuItems.Add(dish);
            return db.SaveChangesAsync();
        });
        return dish;
    }

    private async Task<DailyMenu> StoredAsync(DateOnly date) => (await StoredOnAsync(date))[0];

    private async Task<DailyMenu[]> StoredOnAsync(params DateOnly[] dates)
    {
        var dish = await DishAsync();
        var menus = dates.Select(date => Menu(date, dish.Id)).ToArray();
        await _factory.InDatabaseAsync(db =>
        {
            db.DailyMenus.AddRange(menus);
            return db.SaveChangesAsync();
        });
        return menus;
    }
}
