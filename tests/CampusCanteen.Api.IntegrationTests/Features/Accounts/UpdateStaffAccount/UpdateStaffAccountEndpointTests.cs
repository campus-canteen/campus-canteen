using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.UpdateStaffAccount;

/// <summary>R18: the administrator changes staff accounts, and a changed account's open session ends at its next request.</summary>
public sealed class UpdateStaffAccountEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _admin = null!;
    private HttpClient _manager = null!;
    private Guid _managerId;

    public async Task InitializeAsync()
    {
        _admin = await _factory.CreateClientAsAsync(AccountRole.Administrator);
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _managerId = await _manager.AccountIdAsync();
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_ASignedInManager_When_TheAdministratorDeactivatesIt_Then_Returns200AndTheManagersNextRequestIs401()
    {
        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StaffAccount(_managerId), new UpdateStaffAccountRequest(null, false));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<StaffAccountResponse>();
        body!.IsActive.Should().BeFalse();
        body.Role.Should().Be("Manager");
        (await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == _managerId))).IsActive.Should().BeFalse();
        var next = await _manager.GetAsync(ApiClientExtensions.MenuItems);
        next.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await next.ReadProblemCodeAsync()).Should().Be("Auth.SignInRequired");
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_ADeactivatedManager_When_TheAdministratorReactivatesIt_Then_ItCanSignInAgain()
    {
        await _admin.PutAsJsonAsync(ApiClientExtensions.StaffAccount(_managerId), new UpdateStaffAccountRequest(null, false));

        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StaffAccount(_managerId), new UpdateStaffAccountRequest(null, true));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<StaffAccountResponse>())!.IsActive.Should().BeTrue();
        var email = (await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == _managerId))).Email;
        (await _manager.SignInAsync(email, CanteenApiFactoryBase.TestPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_ASignedInManager_When_MovedToCounterStaff_Then_ItsOldSessionEndsAndANewOneHasTheNewRole()
    {
        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StaffAccount(_managerId), new UpdateStaffAccountRequest("CounterStaff", null));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<StaffAccountResponse>())!.Role.Should().Be("CounterStaff");
        (await _manager.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == _managerId));
        stored.Role.Should().Be(AccountRole.CounterStaff);
        await _manager.SignInAsync(stored.Email, CanteenApiFactoryBase.TestPassword);
        (await _manager.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me))!.Role.Should().Be("CounterStaff");
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AStudent_When_TheAdministratorUpdatesIt_Then_Returns404NotFoundAndChangesNothing()
    {
        var student = await _factory.AddAccountAsync("ana@student.example", AccountRole.Student);

        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StaffAccount(student.Id), new UpdateStaffAccountRequest("Manager", false));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.NotFound");
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == student.Id));
        stored.Role.Should().Be(AccountRole.Student);
        stored.IsActive.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_ARoleThatIsNotStaff_When_Updating_Then_Returns400RoleNotStaffAndChangesNothing()
    {
        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StaffAccount(_managerId), new UpdateStaffAccountRequest("Administrator", false));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.RoleNotStaff");
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == _managerId));
        stored.Role.Should().Be(AccountRole.Manager);
        stored.IsActive.Should().BeTrue();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
