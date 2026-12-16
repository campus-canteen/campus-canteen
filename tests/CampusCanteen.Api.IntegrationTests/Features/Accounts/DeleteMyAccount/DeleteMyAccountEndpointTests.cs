using CampusCanteen.Api.Features.Accounts.DeleteMyAccount;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.DeleteMyAccount;

/// <summary>
/// R37 (D68): a student deletes their account with the password; refused while an order is to collect or money is left;
/// then the account, cart and reset are gone, the orders, ratings and ledger kept with no one behind them, and the
/// session ended.
/// </summary>
public sealed class DeleteMyAccountEndpointTests : IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_APickedUpOrderARatingAnEmptyWalletAndACart_When_Deleting_Then_Returns204AndAnonymises()
    {
        var manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        var soup = await manager.CreateMenuItemAsync("Soup", 10m);
        await manager.PublishMenuAsync(Monday, soup.Id);
        await manager.PublishMenuAsync(Monday.AddDays(1), soup.Id);
        var student = await _factory.CreateStudentAsync();
        var id = await student.AccountIdAsync();
        await _factory.FundWalletAsync(id, 10m);
        var order = await student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await counter.MarkPickedUpAsync(order.Id)).EnsureSuccessStatusCode();
        (await student.RateAsync(order.Id, (soup.Id, true))).EnsureSuccessStatusCode();
        (await student.SaveCartAsync(Monday.AddDays(1), new TimeOnly(12, 0), (soup.Id, 1))).EnsureSuccessStatusCode();

        var response = await DeleteAsync(student, CanteenApiFactoryBase.TestPassword);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Accounts.AnyAsync(a => a.Id == id))).Should().BeFalse();
        (await _factory.InDatabaseAsync(db => db.Carts.AnyAsync(c => c.StudentId == id))).Should().BeFalse();
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(o => o.StudentId == id))).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync(r => r.StudentId == id))).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Wallets.Include(w => w.Entries).SingleAsync(w => w.StudentId == id))).Entries.Should().HaveCount(2);
        (await student.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var report = await manager.GetAsync(ApiClientExtensions.DailyReport(Monday));
        report.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_APasswordReset_When_Deleting_Then_ItIsRemovedWithTheAccount()
    {
        var anonymous = _factory.CreateClient();
        await _factory.RegisterStudentAsync(anonymous, "ana@info.uaic.ro");
        (await anonymous.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new { email = "ana@info.uaic.ro" })).EnsureSuccessStatusCode();
        (await anonymous.SignInAsync("ana@info.uaic.ro")).EnsureSuccessStatusCode();

        var response = await DeleteAsync(anonymous, CanteenApiFactoryBase.TestPassword);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.PendingPasswordResets.CountAsync())).Should().Be(0);
        (await anonymous.SignInAsync("ana@info.uaic.ro")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AWrongPassword_When_Deleting_Then_Returns422AndKeepsTheAccount()
    {
        var student = await _factory.CreateStudentAsync();
        var id = await student.AccountIdAsync();

        var response = await DeleteAsync(student, "not-the-password");

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CurrentPasswordWrong");
        (await _factory.InDatabaseAsync(db => db.Accounts.AnyAsync(a => a.Id == id))).Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AnOrderToCollect_When_Deleting_Then_Returns409UntilItIsCancelled()
    {
        var manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        var soup = await manager.CreateMenuItemAsync("Soup");
        await manager.PublishMenuAsync(Monday, soup.Id);
        var student = await _factory.CreateStudentAsync();
        var order = await student.PlaceOrderAsync(Monday, soup.Id);

        var refused = await DeleteAsync(student, CanteenApiFactoryBase.TestPassword);
        (await student.CancelOrderAsync(order.Id)).EnsureSuccessStatusCode();
        var allowed = await DeleteAsync(student, CanteenApiFactoryBase.TestPassword);

        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await refused.ReadProblemCodeAsync()).Should().Be("Account.HasOrderToCollect");
        allowed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(o => o.Id == order.Id))).Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_MoneyInTheWallet_When_Deleting_Then_Returns409UntilTheCounterPaysItOut()
    {
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        var student = await _factory.CreateStudentAsync();
        var id = await student.AccountIdAsync();
        var email = await _factory.InDatabaseAsync(db => db.Accounts.Where(a => a.Id == id).Select(a => a.Email).SingleAsync());
        await _factory.FundWalletAsync(id, 20m);

        var refused = await DeleteAsync(student, CanteenApiFactoryBase.TestPassword);
        (await counter.PostAsJsonAsync(ApiClientExtensions.Payouts, new { email })).EnsureSuccessStatusCode();
        var allowed = await DeleteAsync(student, CanteenApiFactoryBase.TestPassword);

        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await refused.ReadProblemCodeAsync()).Should().Be("Account.WalletNotEmpty");
        allowed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.BalanceAsync(id)).Should().Be(0m);
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_TheDeletedStudentsOrderAtTheCounter_When_Listed_Then_ItHasNoStudentName()
    {
        var manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        var soup = await manager.CreateMenuItemAsync("Soup");
        await manager.PublishMenuAsync(Monday, soup.Id);
        var student = await _factory.CreateStudentAsync();
        var order = await student.PlaceOrderAsync(Monday, soup.Id);
        (await counter.MarkPickedUpAsync(order.Id)).EnsureSuccessStatusCode();
        (await DeleteAsync(student, CanteenApiFactoryBase.TestPassword)).EnsureSuccessStatusCode();

        var day = await counter.GetStringAsync($"{ApiClientExtensions.Orders}?date=2026-11-02");

        day.Should().Contain(order.Id.ToString()).And.Contain("\"studentName\":null");
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AnotherSessionOfTheStudent_When_TheAccountIsDeleted_Then_ItsNextRequestIs401()
    {
        var anonymous = _factory.CreateClient();
        await _factory.RegisterStudentAsync(anonymous, "ana@info.uaic.ro");
        var phone = _factory.CreateClient();
        (await phone.SignInAsync("ana@info.uaic.ro")).EnsureSuccessStatusCode();
        (await anonymous.SignInAsync("ana@info.uaic.ro")).EnsureSuccessStatusCode();

        (await DeleteAsync(anonymous, CanteenApiFactoryBase.TestPassword)).EnsureSuccessStatusCode();

        var next = await phone.GetAsync(ApiClientExtensions.MyProfile);
        next.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    public void Dispose() => _factory.Dispose();

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, string password) =>
        client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, ApiClientExtensions.MeRoot)
        {
            Content = JsonContent.Create(new DeleteMyAccountRequest(password)),
        });

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FiveWrongPasswords_When_DeletingWithTheRightOne_Then_Returns429WithRetryAfterAndKeepsTheAccount()
    {
        var student = await _factory.CreateStudentAsync();
        var id = await student.AccountIdAsync();
        await WrongPasswordsAsync(student, 5);

        var response = await DeleteAsync(student, CanteenApiFactoryBase.TestPassword);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.TooManySignIns");
        response.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromMinutes(15));
        (await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().CountAsync(a => a.Id == id))).Should().Be(1);
    }

    private static async Task WrongPasswordsAsync(HttpClient client, int times)
    {
        for (var i = 0; i < times; i++)
        {
            (await DeleteAsync(client, "not-the-password")).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        }
    }
}
