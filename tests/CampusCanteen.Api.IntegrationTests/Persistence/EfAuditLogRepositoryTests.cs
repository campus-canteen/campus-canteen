using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary><see cref="EfAuditLogRepository"/> on its own (R45): an entry added in the caller's save and read back as recorded.</summary>
public sealed class EfAuditLogRepositoryTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly CanteenApiFactory _factory = new();

    [Fact]
    public async Task Given_AnEntry_When_AddingAndSaving_Then_ItIsReadBackWithEveryValueInUtc()
    {
        var entry = AuditEntry.Record(
            new NewAuditEntry(Guid.CreateVersion7(), AuditAction.DishChanged, Guid.CreateVersion7())
            {
                TargetLabel = "Tomato soup",
                Amount = 12.55m,
                PreviousAmount = 10m,
                Role = AccountRole.CounterStaff,
                IsActive = false,
            },
            Now);

        await _factory.InDatabaseAsync(async db =>
        {
            await new EfAuditLogRepository(db).AddAsync(entry);
            return await db.SaveChangesAsync();
        });

        var stored = await _factory.InDatabaseAsync(db => db.AuditEntries.AsNoTracking().SingleAsync());
        stored.Should().BeEquivalentTo(entry);
        stored.AtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Given_AnEntryAdded_When_NotSaved_Then_NothingIsStored()
    {
        var entry = AuditEntry.Record(new NewAuditEntry(Guid.CreateVersion7(), AuditAction.MenuDeleted, Guid.CreateVersion7()), Now);

        await _factory.InDatabaseAsync(async db =>
        {
            await new EfAuditLogRepository(db).AddAsync(entry);
            return 0;
        });

        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_NoEntry_When_Adding_Then_Throws()
    {
        var add = () => _factory.InDatabaseAsync(async db =>
        {
            await new EfAuditLogRepository(db).AddAsync(null!);
            return 0;
        });

        await add.Should().ThrowAsync<ArgumentNullException>();
    }

    public void Dispose() => _factory.Dispose();
}
