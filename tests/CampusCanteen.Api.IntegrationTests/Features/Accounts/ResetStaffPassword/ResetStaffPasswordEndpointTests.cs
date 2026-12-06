using CampusCanteen.Api.Features.Accounts.ResetStaffPassword;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.ResetStaffPassword;

/// <summary>R26 (D58), within R18's reach: the administrator sets a staff account's password, and its sessions end.</summary>
public sealed class ResetStaffPasswordEndpointTests : IAsyncLifetime, IDisposable
{
    private const string NewPassword = "a-new-password";

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _admin = null!;
    private HttpClient _counter = null!;
    private Guid _counterId;

    public async Task InitializeAsync()
    {
        _admin = await _factory.CreateClientAsAsync(AccountRole.Administrator);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        _counterId = await _counter.AccountIdAsync();
    }

    [Fact]
    [Trait("Rule", "R26")]
    public async Task Given_ASignedInCounterStaff_When_TheAdministratorResetsItsPassword_Then_Returns204ItsSessionEndsAndTheNewPasswordSignsIn()
    {
        var before = await StoredAsync(_counterId);

        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StaffPassword(_counterId), new ResetStaffPasswordRequest(NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var after = await StoredAsync(_counterId);
        after.SecurityStamp.Should().NotBe(before.SecurityStamp);
        (await _counter.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _counter.SignInAsync(after.Email, CanteenApiFactoryBase.TestPassword)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _counter.SignInAsync(after.Email, NewPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData(AccountRole.Student)]
    [InlineData(AccountRole.Administrator)]
    public async Task Given_AnAccountThatIsNotStaff_When_TheAdministratorResetsItsPassword_Then_Returns404AndChangesNothing(AccountRole role)
    {
        var account = await _factory.AddAccountAsync($"{role}@canteen.example".ToLowerInvariant(), role);

        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StaffPassword(account.Id), new ResetStaffPasswordRequest(NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.NotFound");
        var stored = await StoredAsync(account.Id);
        stored.PasswordHash.Should().Be(account.PasswordHash);
        stored.SecurityStamp.Should().Be(account.SecurityStamp);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AnUnknownId_When_ResettingAPassword_Then_Returns404()
    {
        var accounts = await _factory.InDatabaseAsync(db => db.Accounts.CountAsync());

        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StaffPassword(Guid.CreateVersion7()), new ResetStaffPasswordRequest(NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.NotFound");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(accounts);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_APasswordUnder8Characters_When_Resetting_Then_Returns400AndChangesNothing()
    {
        var before = await StoredAsync(_counterId);

        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StaffPassword(_counterId), new ResetStaffPasswordRequest("short"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.PasswordTooShort");
        (await StoredAsync(_counterId)).PasswordHash.Should().Be(before.PasswordHash);
        (await _counter.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private Task<Account> StoredAsync(Guid id) =>
        _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == id));

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
