using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfFavouriteDishRepository"/> on its own (R43): every method against the migrated in-memory SQLite, the
/// unique (student, dish) index, the cascades with the account and the dish.
/// </summary>
public sealed class EfFavouriteDishRepositoryTests : IAsyncLifetime, IDisposable
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly CanteenApiFactory _factory = new();
    private readonly MenuItem _soup = MenuItem.Create("Soup", "Soup", Price.Create(10m).Value).Value;
    private readonly MenuItem _pasta = MenuItem.Create("Pasta", "Main", Price.Create(20m).Value).Value;
    private Guid _student;
    private Guid _other;

    public async Task InitializeAsync()
    {
        _student = (await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student)).Id;
        _other = (await _factory.AddAccountAsync("dan@info.uaic.ro", AccountRole.Student)).Id;
        await _factory.InDatabaseAsync(db =>
        {
            db.MenuItems.AddRange(_soup, _pasta);
            return db.SaveChangesAsync();
        });
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_AStar_When_AddingAndSaving_Then_ItExistsAndIsReadBackAsUtc()
    {
        await InRepositoryAsync(async (favourites, db) =>
        {
            await favourites.AddAsync(Star(_student, _soup.Id));
            return await db.SaveChangesAsync();
        });

        (await InRepositoryAsync((favourites, _) => favourites.ExistsAsync(_student, _soup.Id))).Should().BeTrue();
        (await InRepositoryAsync((favourites, _) => favourites.ExistsAsync(_student, _pasta.Id))).Should().BeFalse();
        var stored = await InRepositoryAsync((favourites, _) => favourites.GetForStudentAsync(_student));
        stored.Should().ContainSingle().Which.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    [Trait("Rule", "R43")]
    public async Task Given_AStar_When_AddingTheSameAgain_Then_TheSaveIsAConcurrencyConflict()
    {
        await StoredAsync(Star(_student, _soup.Id));

        var saved = await InRepositoryAsync(async (favourites, db) =>
        {
            await favourites.AddAsync(Star(_student, _soup.Id));
            return await new EfUnitOfWork(db).SaveChangesAsync();
        });

        saved.Error.Should().Be(ConcurrencyErrors.Conflict);
    }

    [Fact]
    public async Task Given_StarsOfTwoStudents_When_GettingOnesStars_Then_ReturnsOnlyTheirsNewestFirstAndUntracked()
    {
        var older = Star(_student, _soup.Id, Now);
        var newer = Star(_student, _pasta.Id, Now.AddMinutes(1));
        await StoredAsync(older, newer, Star(_other, _soup.Id));

        var (stars, tracked) = await InRepositoryAsync(async (favourites, db) =>
            (await favourites.GetForStudentAsync(_student), db.ChangeTracker.Entries().Count()));

        stars.Select(f => f.Id).Should().Equal(newer.Id, older.Id);
        tracked.Should().Be(0);
    }

    [Fact]
    public async Task Given_NoStars_When_GettingThem_Then_ReturnsAnEmptyList()
    {
        var stars = await InRepositoryAsync((favourites, _) => favourites.GetForStudentAsync(_student));

        stars.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_AStar_When_RemovingItAndOneThatIsNot_Then_RemovesTheOneThereAndNeverFails()
    {
        var kept = Star(_other, _soup.Id);
        await StoredAsync(Star(_student, _soup.Id), kept);

        await InRepositoryAsync(async (favourites, db) =>
        {
            await favourites.RemoveAsync(_student, _soup.Id);
            await favourites.RemoveAsync(_student, _pasta.Id);
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.AsNoTracking().Select(f => f.Id).ToListAsync())).Should().Equal(kept.Id);
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AStudentsStars_When_TheAccountIsRemoved_Then_TheyGoWithIt()
    {
        var kept = Star(_other, _soup.Id);
        await StoredAsync(Star(_student, _soup.Id), kept);

        await _factory.InDatabaseAsync(async db =>
        {
            db.Accounts.Remove(await db.Accounts.SingleAsync(a => a.Id == _student));
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.AsNoTracking().Select(f => f.Id).ToListAsync())).Should().Equal(kept.Id);
    }

    [Fact]
    public async Task Given_ADishsStars_When_TheDishIsRemoved_Then_TheyGoWithIt()
    {
        var kept = Star(_student, _pasta.Id);
        await StoredAsync(Star(_student, _soup.Id), Star(_other, _soup.Id), kept);

        await _factory.InDatabaseAsync(async db =>
        {
            db.MenuItems.Remove(await db.MenuItems.SingleAsync(m => m.Id == _soup.Id));
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.AsNoTracking().Select(f => f.Id).ToListAsync())).Should().Equal(kept.Id);
    }

    public void Dispose() => _factory.Dispose();

    private static FavouriteDish Star(Guid student, Guid dish, DateTime? at = null) => FavouriteDish.Star(student, dish, at ?? Now).Value;

    private Task<T> InRepositoryAsync<T>(Func<EfFavouriteDishRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfFavouriteDishRepository(db), db));

    private Task<int> StoredAsync(params FavouriteDish[] favourites) => _factory.InDatabaseAsync(db =>
    {
        db.FavouriteDishes.AddRange(favourites);
        return db.SaveChangesAsync();
    });
}
