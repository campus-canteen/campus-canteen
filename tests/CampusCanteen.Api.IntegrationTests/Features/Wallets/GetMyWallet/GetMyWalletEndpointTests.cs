using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Wallets.GetMyWallet;
using CampusCanteen.Api.Features.Wallets.TopUpWallet;

namespace CampusCanteen.Api.IntegrationTests.Features.Wallets.GetMyWallet;

/// <summary>Route 43 over HTTP (D66): the signed-in student's balance and history, newest first, paged.</summary>
[Trait("Decision", "D66")]
public sealed class GetMyWalletEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new(("Canteen:WalletEntriesPageSize", "2"));
    private HttpClient _manager = null!;
    private HttpClient _counter = null!;
    private HttpClient _student = null!;
    private AccountResponse _me = null!;

    [Fact]
    public async Task Given_ATopUpAnOrderAndItsCancel_When_Reading_Then_Returns200WithTheBalanceAndTheNewestPage()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 12.5m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(_me.Email, 20m));
        _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var order = await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await _student.CancelOrderAsync(order.Id);

        var response = await _student.GetAsync(ApiClientExtensions.MyWallet);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMyWalletResponse>();
        body.Should().BeEquivalentTo(new { Balance = 20m, Page = 1, PageSize = 2, TotalCount = 3 });
        body!.Entries.Select(entry => (entry.Kind, entry.Amount, entry.OrderId, entry.MenuDate)).Should().Equal(
            ("Refund", 12.5m, (Guid?)order.Id, (DateOnly?)Monday),
            ("Charge", -12.5m, order.Id, Monday));

        var second = await _student.GetFromJsonAsync<GetMyWalletResponse>($"{ApiClientExtensions.MyWallet}?page=2");
        second!.Entries.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Kind = "TopUp", Amount = 20m, OrderId = (Guid?)null, MenuDate = (DateOnly?)null });
    }

    [Fact]
    public async Task Given_NoWallet_When_Reading_Then_Returns200WithZeroAndNoEntries()
    {
        var response = await _student.GetAsync(ApiClientExtensions.MyWallet);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMyWalletResponse>();
        body!.Balance.Should().Be(0m);
        body.Entries.Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnotherStudentsWallet_When_Reading_Then_ShowsOnlyTheirOwn()
    {
        var other = await _factory.CreateStudentAsync();
        await _factory.FundWalletAsync(await other.AccountIdAsync(), 50m);

        var body = await _student.GetFromJsonAsync<GetMyWalletResponse>(ApiClientExtensions.MyWallet);

        body!.Balance.Should().Be(0m);
        body.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_PageZero_When_Reading_Then_Returns400()
    {
        var response = await _student.GetAsync($"{ApiClientExtensions.MyWallet}?page=0");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Wallet.InvalidPage");
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        _student = await _factory.CreateStudentAsync();
        _me = (await _student.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me))!;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
