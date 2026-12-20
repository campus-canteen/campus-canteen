using CampusCanteen.Domain.Accounts;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfAccountSessionRepository"/> on its own (R44): every method against the migrated in-memory SQLite, the
/// last-seen write outside the unit of work and the cascade with the account.
/// </summary>
public sealed class EfAccountSessionRepositoryTests : IAsyncLifetime, IDisposable
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly CanteenApiFactory _factory = new();
    private Account _ana = null!;
    private Guid _dan;

    public async Task InitializeAsync()
    {
        _ana = await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student);
        _dan = (await _factory.AddAccountAsync("dan@canteen.example", AccountRole.Manager)).Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_ASession_When_AddingAndSaving_Then_ItIsReadBackAsStartedInUtc()
    {
        var session = Start(_ana.Id, Now, "Edge · Windows");

        await InRepositoryAsync(async (sessions, db) =>
        {
            await sessions.AddAsync(session);
            return await db.SaveChangesAsync();
        });

        var stored = (await InRepositoryAsync((sessions, _) => sessions.GetByIdAsync(session.Id))).Value;
        stored.Should().BeEquivalentTo(new { session.Id, AccountId = _ana.Id, Device = "Edge · Windows", SignedInAtUtc = Now, LastSeenAtUtc = Now });
        stored.LastSeenAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Given_AnUnknownId_When_Getting_Then_ReturnsNotFound()
    {
        var result = await InRepositoryAsync((sessions, _) => sessions.GetByIdAsync(Guid.CreateVersion7()));

        result.Error.Code.Should().Be("Session.NotFound");
    }

    [Fact]
    public async Task Given_SessionsOfTwoAccounts_When_GettingOnesSessions_Then_ReturnsOnlyItsOwnLastSeenFirst()
    {
        var older = Start(_ana.Id, Now.AddDays(-1));
        var newer = Start(_ana.Id, Now);
        await StoredAsync(older, newer, Start(_dan, Now));

        var mine = await InRepositoryAsync((sessions, _) => sessions.GetForAccountAsync(_ana.Id));

        mine.Select(session => session.Id).Should().Equal(newer.Id, older.Id);
    }

    [Fact]
    public async Task Given_ThreeSessions_When_RemovingOneAndSaving_Then_TheOthersStay()
    {
        var gone = Start(_ana.Id, Now);
        var kept = Start(_ana.Id, Now);
        await StoredAsync(gone, kept);

        await InRepositoryAsync(async (sessions, db) =>
        {
            await sessions.RemoveAsync(gone.Id);
            await sessions.RemoveAsync(Guid.CreateVersion7());
            return await db.SaveChangesAsync();
        });

        (await StoredIdsAsync()).Should().Equal(kept.Id);
    }

    [Fact]
    public async Task Given_AnAccountsSessions_When_RemovingAllButOne_Then_KeepsThatOneAndOtherAccounts()
    {
        var keep = Start(_ana.Id, Now);
        var dan = Start(_dan, Now);
        await StoredAsync(keep, Start(_ana.Id, Now), Start(_ana.Id, Now), dan);

        await InRepositoryAsync(async (sessions, db) =>
        {
            await sessions.RemoveForAccountAsync(_ana.Id, keep.Id);
            return await db.SaveChangesAsync();
        });

        (await StoredIdsAsync()).Should().BeEquivalentTo([keep.Id, dan.Id]);
    }

    [Fact]
    public async Task Given_AnAccountsSessions_When_RemovingAll_Then_NoneOfItsOwnStays()
    {
        var dan = Start(_dan, Now);
        await StoredAsync(Start(_ana.Id, Now), Start(_ana.Id, Now), dan);

        await InRepositoryAsync(async (sessions, db) =>
        {
            await sessions.RemoveForAccountAsync(_ana.Id);
            return await db.SaveChangesAsync();
        });

        (await StoredIdsAsync()).Should().Equal(dan.Id);
    }

    [Fact]
    public async Task Given_SessionsAtAndJustInsideTheIdleLimit_When_RemovingExpired_Then_OnlyTheOneAtTheLimitGoes()
    {
        var expired = Start(_ana.Id, Now - AccountSession.IdleLimit);
        var open = Start(_ana.Id, Now - AccountSession.IdleLimit + TimeSpan.FromSeconds(1));
        var othersExpired = Start(_dan, Now - AccountSession.IdleLimit);
        await StoredAsync(expired, open, othersExpired);

        await InRepositoryAsync(async (sessions, db) =>
        {
            await sessions.RemoveExpiredAsync(_ana.Id, Now);
            return await db.SaveChangesAsync();
        });

        (await StoredIdsAsync()).Should().BeEquivalentTo([open.Id, othersExpired.Id]);
    }

    [Fact]
    public async Task Given_ASession_When_Seen_Then_TheInstantIsWrittenWithoutASave()
    {
        var session = Start(_ana.Id, Now);
        await StoredAsync(session);

        await InRepositoryAsync(async (sessions, _) =>
        {
            await sessions.SeenAsync(session.Id, Now.AddHours(2));
            await sessions.SeenAsync(Guid.CreateVersion7(), Now.AddHours(2));
            return 0;
        });

        var stored = await _factory.InDatabaseAsync(db => db.AccountSessions.AsNoTracking().SingleAsync());
        stored.LastSeenAtUtc.Should().Be(Now.AddHours(2));
        stored.SignedInAtUtc.Should().Be(Now);
    }

    [Fact]
    public async Task Given_AnAccountWithSessions_When_TheAccountIsDeleted_Then_ItsSessionsGoToo()
    {
        await StoredAsync(Start(_ana.Id, Now));

        await _factory.InDatabaseAsync(db =>
        {
            db.Accounts.Remove(db.Accounts.Single(account => account.Id == _ana.Id));
            return db.SaveChangesAsync();
        });

        (await StoredIdsAsync()).Should().BeEmpty();
    }

    public void Dispose() => _factory.Dispose();

    private static AccountSession Start(Guid accountId, DateTime at, string? device = null) => AccountSession.Start(accountId, device, at).Value;

    private Task<T> InRepositoryAsync<T>(Func<EfAccountSessionRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfAccountSessionRepository(db), db));

    private Task<int> StoredAsync(params AccountSession[] sessions) => _factory.InDatabaseAsync(db =>
    {
        db.AccountSessions.AddRange(sessions);
        return db.SaveChangesAsync();
    });

    private Task<List<Guid>> StoredIdsAsync() =>
        _factory.InDatabaseAsync(db => db.AccountSessions.AsNoTracking().Select(session => session.Id).ToListAsync());
}
