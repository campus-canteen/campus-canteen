using CampusCanteen.Domain.Wallets;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfWalletHistoryReader"/> on its own (D66): the ledger is arranged through the API, then the reader is called
/// directly and the balance, the page and the order's date are pinned, with the SQL commands it sends.
/// </summary>
[Trait("Decision", "D66")]
public sealed class EfWalletHistoryReaderTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_NoWallet_When_Reading_Then_ReturnsZeroAndNoEntries()
    {
        var (page, commands) = await _factory.ReadAsync(db => new EfWalletHistoryReader(db).GetAsync(Guid.CreateVersion7(), 0, 20));

        page.Should().BeEquivalentTo(new WalletHistoryPage(0m, [], 0));
        commands.Should().Be(3);
    }

    [Fact]
    public async Task Given_TopUpsAndAnOrder_When_ReadingTheSecondPage_Then_GivesTheBalanceAndTheOlderEntriesNewestFirst()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 7.5m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var student = await _factory.CreateStudentAsync();
        var studentId = await student.AccountIdAsync();
        await _factory.FundWalletAsync(studentId, 20m);
        _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var order = await student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await _factory.FundWalletAsync(studentId, 5m);
        var other = await _factory.CreateStudentAsync();
        await _factory.FundWalletAsync(await other.AccountIdAsync(), 99m);

        var (page, commands) = await _factory.ReadAsync(db => new EfWalletHistoryReader(db).GetAsync(studentId, 1, 2));

        page.Balance.Should().Be(17.5m);
        page.TotalCount.Should().Be(3);
        page.Entries.Select(entry => (entry.Kind, entry.Amount, entry.OrderId, entry.MenuDate)).Should().Equal(
            (WalletEntryKind.Charge, -7.5m, (Guid?)order.Id, (DateOnly?)Monday),
            (WalletEntryKind.TopUp, 20m, null, null));
        // The balance, the count, the page.
        commands.Should().Be(3);
    }

    [Fact]
    [Trait("Decision", "D67")]
    public async Task Given_ATopUpByCardAndOneAtTheCounter_When_Reading_Then_OnlyTheCardsIsByCard()
    {
        var studentId = await (await _factory.CreateStudentAsync()).AccountIdAsync();
        await _factory.FundWalletAsync(studentId, 20m);
        await _factory.InDatabaseAsync(async db =>
        {
            var wallet = await db.Wallets.Include(w => w.Entries).SingleAsync(w => w.StudentId == studentId);
            wallet.TopUpByCard(50m, "cs_test_1", _factory.Clock.GetUtcNow().UtcDateTime.AddMinutes(1));
            return await db.SaveChangesAsync();
        });

        var (page, _) = await _factory.ReadAsync(db => new EfWalletHistoryReader(db).GetAsync(studentId, 0, 20));

        page.Entries.Select(entry => (entry.Amount, entry.ByCard)).Should().Equal((50m, true), (20m, false));
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
