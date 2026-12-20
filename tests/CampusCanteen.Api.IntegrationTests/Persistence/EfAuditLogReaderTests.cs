using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfAuditLogReader"/> on its own (R45): the period's bounds, newest first, the actor's and an account target's
/// details read now (none once deleted, none for a dish), the paging and the round trips.
/// </summary>
public sealed class EfAuditLogReaderTests : IAsyncLifetime, IDisposable
{
    private static readonly DateTime From = new(2026, 11, 1, 22, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime To = From.AddDays(1);

    private readonly CanteenApiFactory _factory = new();
    private Account _manager = null!;
    private Account _student = null!;

    public async Task InitializeAsync()
    {
        _manager = await _factory.AddAccountAsync("manager@canteen.example", AccountRole.Manager);
        _student = await _factory.AddAccountAsync("ana.pop@info.uaic.ro", AccountRole.Student);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_EntriesAtAndAroundThePeriod_When_Listing_Then_ReturnsThoseFromItsStartToBeforeItsEndNewestFirst()
    {
        var first = Entry(From);
        var last = Entry(To.AddTicks(-10));
        await StoredAsync(Entry(From.AddTicks(-10)), first, last, Entry(To));

        var (rows, commands) = await _factory.ReadAsync(db => new EfAuditLogReader(db).ListAsync(From, To));

        rows.Select(row => row.Id).Should().Equal(last.Id, first.Id);
        commands.Should().Be(1);
    }

    [Fact]
    public async Task Given_TwoEntriesAtOneInstant_When_Listing_Then_TheLaterIdComesFirst()
    {
        var entries = new[] { Entry(From.AddHours(1)), Entry(From.AddHours(1)) };
        await StoredAsync(entries);

        var (rows, _) = await _factory.ReadAsync(db => new EfAuditLogReader(db).ListAsync(From, To));

        rows.Select(row => row.Id).Should().Equal(entries.Select(entry => entry.Id).OrderDescending());
    }

    [Fact]
    public async Task Given_AStudentTopUp_When_Listing_Then_ReturnsTheActorAndTheStudentsEmailReadNow()
    {
        var topUp = Entry(From.AddHours(1), AuditAction.WalletToppedUp, _student.Id, amount: 12.5m);
        await StoredAsync(topUp);

        var (rows, _) = await _factory.ReadAsync(db => new EfAuditLogReader(db).ListAsync(From, To));

        rows.Should().ContainSingle().Which.Should().BeEquivalentTo(new AuditRow(
            topUp.Id, topUp.AtUtc, new AuditActor(_manager.Id, _manager.Name, "manager@canteen.example"), AuditAction.WalletToppedUp,
            new AuditTarget(_student.Id, null, "ana.pop@info.uaic.ro"), new AuditValues(12.5m, null, null, null)));
    }

    [Fact]
    public async Task Given_ADishTarget_When_Listing_Then_ItHasItsLabelAndNoEmail()
    {
        await StoredAsync(Entry(From.AddHours(1), AuditAction.DishDeleted, Guid.CreateVersion7(), label: "Tomato soup"));

        var (rows, _) = await _factory.ReadAsync(db => new EfAuditLogReader(db).ListAsync(From, To));

        rows.Should().ContainSingle().Which.Target.Should().BeEquivalentTo(new { Label = "Tomato soup", Email = (string?)null });
    }

    [Fact]
    public async Task Given_TheActorAndTargetDeleted_When_Listing_Then_TheEntryStaysWithNoNameOrEmail()
    {
        await StoredAsync(Entry(From.AddHours(1), AuditAction.StudentDeactivated, _student.Id));
        await _factory.InDatabaseAsync(async db =>
        {
            db.Accounts.RemoveRange(await db.Accounts.ToListAsync());
            return await db.SaveChangesAsync();
        });

        var (rows, _) = await _factory.ReadAsync(db => new EfAuditLogReader(db).ListAsync(From, To));

        var row = rows.Should().ContainSingle().Subject;
        row.Actor.Should().Be(new AuditActor(_manager.Id, null, null));
        row.Target.Should().Be(new AuditTarget(_student.Id, null, null));
    }

    [Fact]
    public async Task Given_ThreeEntries_When_ReadingPageTwoOfTwo_Then_ReturnsTheOldestCountsAllInTwoRoundTrips()
    {
        var oldest = Entry(From.AddHours(1));
        await StoredAsync(oldest, Entry(From.AddHours(2)), Entry(From.AddHours(3)), Entry(To));

        var (page, commands) = await _factory.ReadAsync(db => new EfAuditLogReader(db).GetPageAsync(From, To, 2, 2));

        page.TotalCount.Should().Be(3);
        page.Entries.Should().ContainSingle().Which.Id.Should().Be(oldest.Id);
        commands.Should().Be(2);
    }

    [Fact]
    public async Task Given_NothingInThePeriod_When_ReadingAPage_Then_ReturnsAnEmptyPage()
    {
        await StoredAsync(Entry(To));

        var (page, _) = await _factory.ReadAsync(db => new EfAuditLogReader(db).GetPageAsync(From, To, 0, 50));

        page.Entries.Should().BeEmpty();
        page.TotalCount.Should().Be(0);
    }

    public void Dispose() => _factory.Dispose();

    private AuditEntry Entry(DateTime atUtc, AuditAction action = AuditAction.DishCreated, Guid? target = null, string? label = null, decimal? amount = null) =>
        AuditEntry.Record(new NewAuditEntry(_manager.Id, action, target ?? Guid.CreateVersion7()) { TargetLabel = label, Amount = amount }, atUtc);

    private Task<int> StoredAsync(params AuditEntry[] entries) =>
        _factory.InDatabaseAsync(async db =>
        {
            db.AuditEntries.AddRange(entries);
            return await db.SaveChangesAsync();
        });
}
