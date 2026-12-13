using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Wallets.PayOutWallet;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.IntegrationTests.Features.Wallets.PayOutWallet;

/// <summary>Route 45 over HTTP (D66, D68): the counter pays a student's whole balance out, leaving the wallet at zero.</summary>
[Trait("Decision", "D66")]
public sealed class PayOutWalletEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _counter = null!;
    private AccountResponse _student = null!;
    private Guid _counterId;

    [Fact]
    public async Task Given_AWalletWithMoney_When_PayingOut_Then_Returns200AndTheWalletHoldsZero()
    {
        await _factory.FundWalletAsync(_student.Id, 42.75m);

        var response = await _counter.PostAsJsonAsync(ApiClientExtensions.Payouts, new PayOutWalletRequest(_student.Email));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PayOutWalletResponse>();
        body.Should().BeEquivalentTo(new { StudentId = _student.Id, _student.Email, Amount = 42.75m, Balance = 0m });
        (await _factory.BalanceAsync(_student.Id)).Should().Be(0m);
        var payout = await _factory.InDatabaseAsync(db => db.Wallets.AsNoTracking()
            .SelectMany(wallet => wallet.Entries)
            .SingleAsync(entry => entry.Kind == WalletEntryKind.Payout));
        payout.Id.Should().Be(body!.EntryId);
        payout.Amount.Should().Be(-42.75m);
        payout.ByAccountId.Should().Be(_counterId);
    }

    [Fact]
    public async Task Given_AWalletPaidOutAlready_When_PayingOutAgain_Then_Returns422AndAddsNoEntry()
    {
        await _factory.FundWalletAsync(_student.Id, 10m);
        await _counter.PostAsJsonAsync(ApiClientExtensions.Payouts, new PayOutWalletRequest(_student.Email));

        var response = await _counter.PostAsJsonAsync(ApiClientExtensions.Payouts, new PayOutWalletRequest(_student.Email));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Wallet.Empty");
        (await _factory.InDatabaseAsync(db => db.Wallets.SelectMany(wallet => wallet.Entries).CountAsync())).Should().Be(2);
    }

    [Fact]
    public async Task Given_NoWallet_When_PayingOut_Then_Returns422AndOpensNone()
    {
        var response = await _counter.PostAsJsonAsync(ApiClientExtensions.Payouts, new PayOutWalletRequest(_student.Email));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Wallet.Empty");
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData("not-an-email", HttpStatusCode.BadRequest, "Account.EmailInvalid")]
    [InlineData("nobody@info.uaic.ro", HttpStatusCode.NotFound, "Account.NotFound")]
    public async Task Given_AnEmailThatIsNoStudent_When_PayingOut_Then_ReturnsTheError(string email, HttpStatusCode status, string code)
    {
        var response = await _counter.PostAsJsonAsync(ApiClientExtensions.Payouts, new PayOutWalletRequest(email));

        response.StatusCode.Should().Be(status);
        (await response.ReadProblemCodeAsync()).Should().Be(code);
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
