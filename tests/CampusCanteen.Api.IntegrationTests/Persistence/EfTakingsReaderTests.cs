using CampusCanteen.Domain.Wallets;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfTakingsReader"/> on its own (D66): the data is arranged through the API, then the reader is called directly
/// and each day's money is pinned, with the SQL commands it sends.
/// </summary>
[Trait("Decision", "D66")]
public sealed class EfTakingsReaderTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Wednesday = Monday.AddDays(2);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_NoOrdersInThePeriod_When_Reading_Then_ReturnsNoDaysAfterTwoCommands()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var student = await _factory.CreateStudentAsync();
        await _factory.FundWalletAsync(await student.AccountIdAsync(), 30m);

        var (days, commands) = await _factory.ReadAsync(db => new EfTakingsReader(db).GetAsync(Monday, Tuesday));

        days.Should().BeEmpty();
        commands.Should().Be(2);
    }

    [Fact]
    [Trait("Rule", "R33")]
    public async Task Given_WalletAndCounterOrdersOnThreeDays_When_ReadingTwo_Then_GivesEachDaysMoneyOldestFirst()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);
        await _manager.PublishMenuAsync(Wednesday, soup.Id);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        var wallet = await _factory.CreateStudentAsync();
        await _factory.FundWalletAsync(await wallet.AccountIdAsync(), 100m);
        var counterPaid = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Tuesday, soup.Id);
        var mondayOrder = await wallet.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await wallet.CancelOrderAsync((await wallet.PlaceOrderAsync(Tuesday, soup.Id, "Wallet")).Id)).EnsureSuccessStatusCode();
        await wallet.PlaceOrderAsync(Wednesday, soup.Id, "Wallet");
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await counter.MarkNoShowAsync(mondayOrder.Id);
        _factory.Clock.Advance(TimeSpan.FromDays(1));
        await counter.MarkPickedUpAsync(counterPaid.Id);

        var (days, commands) = await _factory.ReadAsync(db => new EfTakingsReader(db).GetAsync(Monday, Tuesday));

        days.Should().Equal(
            new DayTakings(Monday, TakenWallet: 10m, TakenCounter: 0m, Refunded: 0m, KeptFromNoShows: 10m),
            new DayTakings(Tuesday, TakenWallet: 0m, TakenCounter: 10m, Refunded: 10m, KeptFromNoShows: 0m));
        // The wallet entries, then the counter's lines.
        commands.Should().Be(2);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
