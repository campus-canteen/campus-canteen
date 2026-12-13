using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Wallets.TopUpWallet;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.IntegrationTests.Features.Wallets.TopUpWallet;

/// <summary>Route 44 over HTTP (D66): the counter credits cash to a student's wallet, found by email.</summary>
[Trait("Decision", "D66")]
public sealed class TopUpWalletEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _counter = null!;
    private AccountResponse _student = null!;
    private Guid _counterId;

    [Fact]
    public async Task Given_AStudentWithNoWallet_When_ToppingUp_Then_Returns201AndTheLedgerHasTheTopUpByTheCounter()
    {
        var response = await _counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(_student.Email.ToUpperInvariant(), 25.50m));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<TopUpWalletResponse>();
        body.Should().BeEquivalentTo(new { StudentId = _student.Id, _student.Email, _student.Name, Amount = 25.50m, Balance = 25.50m });
        (await _factory.BalanceAsync(_student.Id)).Should().Be(25.50m);
        var entry = await _factory.InDatabaseAsync(db => db.Wallets.AsNoTracking().SelectMany(wallet => wallet.Entries).SingleAsync());
        entry.Id.Should().Be(body!.EntryId);
        entry.Kind.Should().Be(WalletEntryKind.TopUp);
        entry.ByAccountId.Should().Be(_counterId);
        entry.Reference.Should().StartWith("counter:");
    }

    [Fact]
    public async Task Given_TwoTopUps_When_ToppingUp_Then_BothGoIntoTheOneWallet()
    {
        await _counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(_student.Email, 10m));

        var response = await _counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(_student.Email, 500m));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await response.Content.ReadFromJsonAsync<TopUpWalletResponse>())!.Balance.Should().Be(510m);
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(1);
        (await _factory.BalanceAsync(_student.Id)).Should().Be(510m);
    }

    [Theory]
    [InlineData(0.99)]
    [InlineData(500.01)]
    [InlineData(10.005)]
    public async Task Given_AnAmountOutOfRange_When_ToppingUp_Then_Returns400AndOpensNoWallet(double amount)
    {
        var response = await _counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(_student.Email, (decimal)amount));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Wallet.InvalidTopUp");
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_NoEmail_When_ToppingUp_Then_Returns400()
    {
        var response = await _counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(null, 10m));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.EmailRequired");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_AnEmailThatIsNoStudent_When_ToppingUp_Then_Returns404AndOpensNoWallet(bool staff)
    {
        var email = staff
            ? (await _counter.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me))!.Email
            : "nobody@info.uaic.ro";

        var response = await _counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(email, 10m));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.NotFound");
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        _counterId = await _counter.AccountIdAsync();
        var student = await _factory.CreateStudentAsync();
        _student = (await student.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me))!;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
