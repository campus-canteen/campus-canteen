using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Waitlists;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfWaitlistRepository"/> on its own (R41, D70): every method against the migrated in-memory SQLite, the
/// unique (student, day, dish) index, the cascade with the account.
/// </summary>
public sealed class EfWaitlistRepositoryTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly CanteenApiFactory _factory = new();
    private readonly Guid _soup = Guid.CreateVersion7();
    private readonly Guid _pasta = Guid.CreateVersion7();
    private Guid _student;
    private Guid _other;

    public async Task InitializeAsync()
    {
        _student = (await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student)).Id;
        _other = (await _factory.AddAccountAsync("dan@info.uaic.ro", AccountRole.Student)).Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_AnEntry_When_AddingAndSaving_Then_ItExistsAndIsReadBackAsUtc()
    {
        await InRepositoryAsync(async (waitlists, db) =>
        {
            await waitlists.AddAsync(Entry(_student, Monday, _soup));
            return await db.SaveChangesAsync();
        });

        (await InRepositoryAsync((waitlists, _) => waitlists.ExistsAsync(_student, Monday, _soup))).Should().BeTrue();
        (await InRepositoryAsync((waitlists, _) => waitlists.ExistsAsync(_student, Monday, _pasta))).Should().BeFalse();
        var stored = await InRepositoryAsync((waitlists, _) => waitlists.GetForStudentAsync(_student));
        stored.Should().ContainSingle().Which.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    [Trait("Rule", "R41")]
    public async Task Given_AnEntry_When_AddingTheSameAgain_Then_TheSaveIsAConcurrencyConflict()
    {
        await StoredAsync(Entry(_student, Monday, _soup));

        var saved = await InRepositoryAsync(async (waitlists, db) =>
        {
            await waitlists.AddAsync(Entry(_student, Monday, _soup));
            return await new EfUnitOfWork(db).SaveChangesAsync();
        });

        saved.Error.Should().Be(ConcurrencyErrors.Conflict);
    }

    [Fact]
    public async Task Given_EntriesOnTwoDays_When_GettingTheDaysDishes_Then_ReturnsThemInTheOrderJoined()
    {
        await StoredAsync(
            Entry(_student, Monday, _pasta, Now),
            Entry(_student, Monday, _soup, Now.AddMinutes(1)),
            Entry(_student, Monday.AddDays(1), Guid.CreateVersion7()),
            Entry(_other, Monday, Guid.CreateVersion7()));

        var dishes = await InRepositoryAsync((waitlists, _) => waitlists.GetDishesAsync(_student, Monday));

        dishes.Should().Equal(_pasta, _soup);
    }

    [Fact]
    public async Task Given_EveryoneWaiting_When_GettingThoseForTheDishes_Then_ReturnsThemOldestFirst()
    {
        var second = Entry(_other, Monday, _soup, Now.AddMinutes(1));
        var first = Entry(_student, Monday, _soup, Now);
        await StoredAsync(second, first, Entry(_student, Monday, _pasta), Entry(_student, Monday.AddDays(1), _soup));

        var waiting = await InRepositoryAsync((waitlists, _) => waitlists.GetWaitingAsync(Monday, [_soup]));

        waiting.Select(e => e.Id).Should().Equal(first.Id, second.Id);
    }

    [Fact]
    public async Task Given_EntriesRead_When_RemovingThem_Then_OnlyTheyAreGone()
    {
        var kept = Entry(_student, Monday, _pasta);
        await StoredAsync(Entry(_student, Monday, _soup), Entry(_other, Monday, _soup), kept);

        await InRepositoryAsync(async (waitlists, db) =>
        {
            await waitlists.RemoveAsync(await waitlists.GetWaitingAsync(Monday, [_soup]));
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.WaitlistEntries.AsNoTracking().Select(e => e.Id).ToListAsync())).Should().Equal(kept.Id);
    }

    [Fact]
    public async Task Given_AnEntry_When_RemovingItAndOneThatIsNot_Then_RemovesTheOneThereAndNeverFails()
    {
        await StoredAsync(Entry(_student, Monday, _soup));

        await InRepositoryAsync(async (waitlists, db) =>
        {
            await waitlists.RemoveAsync(_student, Monday, _soup);
            await waitlists.RemoveAsync(_student, Monday, _pasta);
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.WaitlistEntries.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_PastAndTodaysEntries_When_RemovingBeforeToday_Then_KeepsTodaysAndOtherStudents()
    {
        var today = Entry(_student, Monday, _soup);
        var othersPast = Entry(_other, Monday.AddDays(-1), _soup);
        await StoredAsync(Entry(_student, Monday.AddDays(-1), _soup), today, othersPast);

        await InRepositoryAsync(async (waitlists, db) =>
        {
            await waitlists.RemoveBeforeAsync(_student, Monday);
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.WaitlistEntries.AsNoTracking().Select(e => e.Id).ToListAsync()))
            .Should().BeEquivalentTo([today.Id, othersPast.Id]);
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AStudentsEntries_When_TheAccountIsRemoved_Then_TheyGoWithIt()
    {
        var kept = Entry(_other, Monday, _soup);
        await StoredAsync(Entry(_student, Monday, _soup), kept);

        await _factory.InDatabaseAsync(async db =>
        {
            db.Accounts.Remove(await db.Accounts.SingleAsync(a => a.Id == _student));
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.WaitlistEntries.AsNoTracking().Select(e => e.Id).ToListAsync())).Should().Equal(kept.Id);
    }

    public void Dispose() => _factory.Dispose();

    private static WaitlistEntry Entry(Guid student, DateOnly day, Guid dish, DateTime? at = null) =>
        WaitlistEntry.Join(student, day, dish, at ?? Now).Value;

    private Task<T> InRepositoryAsync<T>(Func<EfWaitlistRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfWaitlistRepository(db), db));

    private Task<int> StoredAsync(params WaitlistEntry[] entries) => _factory.InDatabaseAsync(db =>
    {
        db.WaitlistEntries.AddRange(entries);
        return db.SaveChangesAsync();
    });
}
