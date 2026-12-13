using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfMenuItemRepository"/> on its own (teacher's review MIN-01, step F7): every method against the migrated
/// in-memory SQLite, each in its own <c>DbContext</c> scope as a request has, and saved the way the unit of work saves.
/// </summary>
public sealed class EfMenuItemRepositoryTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();

    [Fact]
    public async Task Given_ANewDish_When_Adding_Then_ItIsSavedAndReadBack()
    {
        var soup = Dish("Tomato soup");

        var added = await InRepositoryAsync(async (dishes, db) =>
        {
            var result = await dishes.AddAsync(soup);
            await db.SaveChangesAsync();
            return result;
        });

        added.Value.Should().BeSameAs(soup);
        var stored = await InRepositoryAsync((dishes, _) => dishes.GetByIdAsync(soup.Id));
        stored.Value.Name.Should().Be("Tomato soup");
        stored.Value.Price.Amount.Should().Be(12.50m);
    }

    [Fact]
    public async Task Given_ADishAlreadyStored_When_AddingItAgain_Then_ReturnsDuplicateIdAndAddsNothing()
    {
        var soup = await StoredAsync(Dish("Tomato soup"));

        var added = await InRepositoryAsync(async (dishes, db) =>
        {
            var result = await dishes.AddAsync(soup);
            return (result, tracked: db.ChangeTracker.Entries().Count());
        });

        added.result.Error.Code.Should().Be("MenuItem.DuplicateId");
        added.tracked.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_AnUnknownId_When_GettingById_Then_ReturnsNotFound()
    {
        var unknown = Guid.CreateVersion7();

        var result = await InRepositoryAsync((dishes, _) => dishes.GetByIdAsync(unknown));

        result.Error.Code.Should().Be("MenuItem.NotFound");
    }

    [Fact]
    public async Task Given_DishesOfMixedCase_When_GettingAll_Then_TheyAreOrderedByNameIgnoringCaseAndUntracked()
    {
        await StoredAsync(Dish("cherry pie"), Dish("Apple cake"), Dish("banana bread"));

        var all = await InRepositoryAsync(async (dishes, db) => (list: await dishes.GetAllAsync(), tracked: db.ChangeTracker.Entries().Count()));

        all.list.Select(dish => dish.Name).Should().Equal("Apple cake", "banana bread", "cherry pie");
        all.tracked.Should().Be(0);
    }

    [Fact]
    public async Task Given_SomeKnownIdsAndAnUnknownOne_When_GettingByIds_Then_ReturnsOnlyTheKnownOnesAsked()
    {
        var soup = Dish("Tomato soup");
        var stew = Dish("Bean stew");
        await StoredAsync(soup, stew, Dish("Rice"));

        var found = await InRepositoryAsync((dishes, _) => dishes.GetByIdsAsync([soup.Id, stew.Id, Guid.CreateVersion7()]));

        found.Select(dish => dish.Id).Should().BeEquivalentTo([soup.Id, stew.Id]);
    }

    [Theory]
    [Trait("Rule", "R12")]
    [InlineData("Tomato soup", true)]
    [InlineData("  TOMATO SOUP  ", true)]
    [InlineData("Tomato", false)]
    public async Task Given_AStoredDish_When_CheckingANameWithNoExclusion_Then_MatchesTrimmedAndIgnoringCase(string name, bool expected)
    {
        await StoredAsync(Dish("Tomato soup"));

        var exists = await InRepositoryAsync((dishes, _) => dishes.ExistsWithNameAsync(name, excludingId: null));

        exists.Should().Be(expected);
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_TheOnlyDishWithTheName_When_CheckingItsNameExcludingItself_Then_ItDoesNotCount()
    {
        var soup = await StoredAsync(Dish("Tomato soup"));

        var exists = await InRepositoryAsync((dishes, _) => dishes.ExistsWithNameAsync("tomato soup", soup.Id));

        exists.Should().BeFalse();
    }

    [Fact]
    public async Task Given_ATrackedDish_When_UpdatingAndSaving_Then_TheChangeIsStored()
    {
        var soup = await StoredAsync(Dish("Tomato soup"));

        var updated = await InRepositoryAsync(async (dishes, db) =>
        {
            var tracked = (await dishes.GetByIdAsync(soup.Id)).Value;
            tracked.SetActive(false);
            var result = await dishes.UpdateAsync(tracked);
            await db.SaveChangesAsync();
            return result;
        });

        updated.IsSuccess.Should().BeTrue();
        (await StoredDishAsync(soup.Id)).IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Given_ADishReadInAnotherScope_When_UpdatingAndSaving_Then_ItIsAttachedAndStored()
    {
        var soup = await StoredAsync(Dish("Tomato soup"));
        soup.SetActive(false);

        var updated = await InRepositoryAsync(async (dishes, db) =>
        {
            var result = await dishes.UpdateAsync(soup);
            await db.SaveChangesAsync();
            return result;
        });

        updated.Value.Should().BeSameAs(soup);
        (await StoredDishAsync(soup.Id)).IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Given_ADishNeverStored_When_Updating_Then_ReturnsNotFoundAndAttachesNothing()
    {
        var soup = Dish("Tomato soup");

        var updated = await InRepositoryAsync(async (dishes, db) => (result: await dishes.UpdateAsync(soup), tracked: db.ChangeTracker.Entries().Count()));

        updated.result.Error.Code.Should().Be("MenuItem.NotFound");
        updated.tracked.Should().Be(0);
    }

    [Fact]
    public async Task Given_AStoredDish_When_DeletingAndSaving_Then_ItIsGone()
    {
        var soup = await StoredAsync(Dish("Tomato soup"));

        var deleted = await InRepositoryAsync(async (dishes, db) =>
        {
            var result = await dishes.DeleteAsync(soup.Id);
            await db.SaveChangesAsync();
            return result;
        });

        deleted.IsSuccess.Should().BeTrue();
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownId_When_Deleting_Then_ReturnsNotFound()
    {
        await StoredAsync(Dish("Tomato soup"));

        var deleted = await InRepositoryAsync((dishes, _) => dishes.DeleteAsync(Guid.CreateVersion7()));

        deleted.Error.Code.Should().Be("MenuItem.NotFound");
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(1);
    }

    public void Dispose() => _factory.Dispose();

    private static MenuItem Dish(string name) => MenuItem.Create(name, "Soup", Price.Create(12.50m).Value).Value;

    private Task<T> InRepositoryAsync<T>(Func<EfMenuItemRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfMenuItemRepository(db), db));

    private async Task<MenuItem> StoredAsync(params MenuItem[] items)
    {
        await _factory.InDatabaseAsync(db =>
        {
            db.MenuItems.AddRange(items);
            return db.SaveChangesAsync();
        });
        return items[0];
    }

    private Task<MenuItem> StoredDishAsync(Guid id) =>
        _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().SingleAsync(dish => dish.Id == id));
}
