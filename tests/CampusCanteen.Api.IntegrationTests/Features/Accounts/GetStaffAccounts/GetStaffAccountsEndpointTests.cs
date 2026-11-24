using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.GetStaffAccounts;

public sealed class GetStaffAccountsEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _admin = null!;

    public async Task InitializeAsync() => _admin = await _factory.CreateClientAsAsync(AccountRole.Administrator);

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_EveryRole_When_TheAdministratorListsStaff_Then_Returns200WithOnlyTheStaffAccounts()
    {
        await _factory.AddAccountAsync("manager@canteen.example", AccountRole.Manager);
        await _factory.AddAccountAsync("counter@canteen.example", AccountRole.CounterStaff);
        await _factory.AddAccountAsync("ana@student.example", AccountRole.Student);

        var response = await _admin.GetAsync(ApiClientExtensions.Staff);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var staff = await response.Content.ReadFromJsonAsync<List<StaffAccountResponse>>();
        staff!.Select(a => (a.Email, a.Role, a.IsActive)).Should().BeEquivalentTo(
            [("counter@canteen.example", "CounterStaff", true), ("manager@canteen.example", "Manager", true)]);
        var stored = await _factory.InDatabaseAsync(db =>
            db.Accounts.AsNoTracking().CountAsync(a => a.Role == AccountRole.Manager || a.Role == AccountRole.CounterStaff));
        stored.Should().Be(staff!.Count);
    }

    [Fact]
    public async Task Given_NoStaff_When_TheAdministratorListsStaff_Then_Returns200WithAnEmptyList()
    {
        var response = await _admin.GetAsync(ApiClientExtensions.Staff);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<List<StaffAccountResponse>>()).Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R16")]
    public async Task Given_TheManager_When_ListingStaff_Then_Returns403Forbidden()
    {
        var manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

        var response = await manager.GetAsync(ApiClientExtensions.Staff);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemCodeAsync()).Should().Be("Auth.Forbidden");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(2);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
