using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Wallets;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfWalletRepository"/> on its own (D66): every method against the migrated in-memory SQLite, the ledger read
/// back in order with its amounts and UTC times, the unique student and reference indexes, and the <c>Version</c> token
/// that stops two requests spending the same money.
/// </summary>
[Trait("Decision", "D66")]
public sealed class EfWalletRepositoryTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly CanteenApiFactory _factory = new();
    private readonly Guid _student = Guid.CreateVersion7();
    private readonly Guid _counter = Guid.CreateVersion7();

    [Fact]
    public async Task Given_ANewWallet_When_AddingAndSaving_Then_ItIsReadBackWithItsLedger()
    {
        var wallet = Wallet.Open(_student);
        wallet.TopUp(25.5m, "counter:1", _counter, Now);
        wallet.Charge(Guid.CreateVersion7(), 7.25m, Now.AddMinutes(1));

        var added = await InRepositoryAsync(async (wallets, db) =>
        {
            var result = await wallets.AddAsync(wallet);
            await db.SaveChangesAsync();
            return result;
        });

        added.Value.Should().BeSameAs(wallet);
        var stored = (await InRepositoryAsync((wallets, _) => wallets.GetByStudentIdAsync(_student))).Value;
        stored.Balance.Should().Be(18.25m);
        stored.Entries.Select(entry => entry.Kind).Should().Equal(WalletEntryKind.TopUp, WalletEntryKind.Charge);
        stored.Entries[0].ByAccountId.Should().Be(_counter);
        stored.Entries[1].OrderId.Should().NotBeNull();
        stored.Entries[1].CreatedAtUtc.Should().Be(Now.AddMinutes(1));
        stored.Entries[1].CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Given_NoWallet_When_Getting_Then_ReturnsNotFound()
    {
        var result = await InRepositoryAsync((wallets, _) => wallets.GetByStudentIdAsync(_student));

        result.Error.Code.Should().Be("Wallet.NotFound");
    }

    [Fact]
    public async Task Given_AStoredWallet_When_AddingASecondForTheStudent_Then_ReturnsAlreadyExists()
    {
        await StoredAsync(Wallet.Open(_student));

        var added = await InRepositoryAsync((wallets, _) => wallets.AddAsync(Wallet.Open(_student)));

        added.Error.Code.Should().Be("Wallet.AlreadyExists");
    }

    [Fact]
    public async Task Given_TwoFirstWalletsAtOnce_When_Saving_Then_TheSecondIsAConcurrencyConflict()
    {
        var saved = await InRepositoryAsync(async (wallets, db) =>
        {
            await wallets.AddAsync(Wallet.Open(_student));
            await StoredAsync(Wallet.Open(_student));
            return await new EfUnitOfWork(db).SaveChangesAsync();
        });

        saved.Error.Should().Be(ConcurrencyErrors.Conflict);
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_ATrackedWallet_When_ChargingUpdatingAndSaving_Then_TheEntryIsStoredAndTheVersionRenewed()
    {
        await StoredAsync(Funded(20m));
        var before = await VersionAsync();

        var saved = await InRepositoryAsync(async (wallets, db) =>
        {
            var tracked = (await wallets.GetByStudentIdAsync(_student)).Value;
            tracked.Charge(Guid.CreateVersion7(), 5m, Now);
            await wallets.UpdateAsync(tracked);
            return await new EfUnitOfWork(db).SaveChangesAsync();
        });

        saved.IsSuccess.Should().BeTrue();
        (await _factory.BalanceAsync(_student)).Should().Be(15m);
        (await VersionAsync()).Should().NotBe(before);
    }

    [Fact]
    public async Task Given_TwoRequestsReadingOneWallet_When_BothSpendAndSave_Then_TheSecondIsAConcurrencyConflict()
    {
        await StoredAsync(Funded(10m));

        var saved = await InRepositoryAsync(async (first, firstDb) =>
        {
            var mine = (await first.GetByStudentIdAsync(_student)).Value;
            var theirs = await InRepositoryAsync(async (second, secondDb) =>
            {
                var other = (await second.GetByStudentIdAsync(_student)).Value;
                other.Charge(Guid.CreateVersion7(), 10m, Now);
                await second.UpdateAsync(other);
                return await new EfUnitOfWork(secondDb).SaveChangesAsync();
            });
            theirs.IsSuccess.Should().BeTrue();

            mine.Charge(Guid.CreateVersion7(), 10m, Now);
            await first.UpdateAsync(mine);
            return await new EfUnitOfWork(firstDb).SaveChangesAsync();
        });

        saved.Error.Should().Be(ConcurrencyErrors.Conflict);
        (await _factory.BalanceAsync(_student)).Should().Be(0m);
    }

    [Fact]
    public async Task Given_AReferenceAlreadyStored_When_SavingAnotherEntryWithIt_Then_TheSaveIsAConcurrencyConflict()
    {
        await StoredAsync(Funded(10m, "card:pi_1"));
        var other = Guid.CreateVersion7();

        var saved = await InRepositoryAsync(async (wallets, db) =>
        {
            var wallet = Wallet.Open(other);
            wallet.TopUp(5m, "card:pi_1", _counter, Now);
            await wallets.AddAsync(wallet);
            return await new EfUnitOfWork(db).SaveChangesAsync();
        });

        saved.Error.Should().Be(ConcurrencyErrors.Conflict);
    }

    [Fact]
    public async Task Given_AWalletNeverStored_When_Updating_Then_ReturnsNotFound()
    {
        var updated = await InRepositoryAsync((wallets, _) => wallets.UpdateAsync(Wallet.Open(_student)));

        updated.Error.Code.Should().Be("Wallet.NotFound");
    }

    [Fact]
    public async Task Given_AStoredWalletNotTracked_When_Updating_Then_ReturnsIt()
    {
        var wallet = await StoredAsync(Funded(10m));

        var updated = await InRepositoryAsync((wallets, _) => wallets.UpdateAsync(wallet));

        updated.Value.Should().BeSameAs(wallet);
    }

    public void Dispose() => _factory.Dispose();

    private Wallet Funded(decimal amount, string reference = "counter:1")
    {
        var wallet = Wallet.Open(_student);
        wallet.TopUp(amount, reference, _counter, Now);
        return wallet;
    }

    private Task<Guid> VersionAsync() =>
        _factory.InDatabaseAsync(db => db.Wallets.Select(wallet => EF.Property<Guid>(wallet, "Version")).SingleAsync());

    private Task<T> InRepositoryAsync<T>(Func<EfWalletRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfWalletRepository(db), db));

    private async Task<Wallet> StoredAsync(Wallet wallet)
    {
        await _factory.InDatabaseAsync(db =>
        {
            db.Wallets.Add(wallet);
            return db.SaveChangesAsync();
        });
        return wallet;
    }
}
