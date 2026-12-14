using CampusCanteen.Api.Features.Accounts.GetStudentAccounts;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.StudentAccounts;

/// <summary>R18 widened by D68: the administrator lists, searches, deactivates and reactivates students.</summary>
public sealed class StudentAccountsEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _admin = null!;

    public async Task InitializeAsync() => _admin = await _factory.CreateClientAsAsync(AccountRole.Administrator);

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_StudentsAndStaff_When_Listing_Then_ReturnsOnlyStudentsByName()
    {
        await _factory.AddAccountAsync("zoe@info.uaic.ro", AccountRole.Student);
        await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student);
        await _factory.AddAccountAsync("manager@canteen.example", AccountRole.Manager);

        var page = await _admin.GetFromJsonAsync<GetStudentAccountsResponse>(ApiClientExtensions.Students);

        page!.TotalCount.Should().Be(2);
        page.Students.Select(s => s.Email).Should().Equal("ana@info.uaic.ro", "zoe@info.uaic.ro");
        page.Page.Should().Be(1);
        page.PageSize.Should().Be(20);
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData("ZOE", 1)]
    [InlineData("info.uaic", 2)]
    [InlineData("%", 0)]
    [InlineData("_", 0)]
    public async Task Given_ASearch_When_Listing_Then_MatchesNameOrEmailIgnoringCaseAndWildcardsMatchThemselves(string search, int count)
    {
        await _factory.AddAccountAsync("zoe@info.uaic.ro", AccountRole.Student);
        await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student);

        var page = await _admin.GetFromJsonAsync<GetStudentAccountsResponse>($"{ApiClientExtensions.Students}?search={Uri.EscapeDataString(search)}");

        page!.TotalCount.Should().Be(count);
    }

    [Fact]
    public async Task Given_PageZero_When_Listing_Then_Returns400InvalidPage()
    {
        var response = await _admin.GetAsync($"{ApiClientExtensions.Students}?page=0");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.InvalidPage");
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_ASignedInStudent_When_TheAdministratorDeactivatesIt_Then_ItsSessionEndsAndItCannotSignInUntilReactivated()
    {
        var anonymous = _factory.CreateClient();
        await _factory.RegisterStudentAsync(anonymous, "ana@info.uaic.ro");
        (await anonymous.SignInAsync("ana@info.uaic.ro")).EnsureSuccessStatusCode();
        var id = await anonymous.AccountIdAsync();

        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StudentAccount(id), new UpdateStudentAccountRequest(false));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<StudentAccountResponse>())!.IsActive.Should().BeFalse();
        (await anonymous.GetAsync(ApiClientExtensions.MyOrders)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var signIn = await anonymous.SignInAsync("ana@info.uaic.ro");
        signIn.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await signIn.ReadProblemCodeAsync()).Should().Be("Account.InvalidCredentials");

        (await _admin.PutAsJsonAsync(ApiClientExtensions.StudentAccount(id), new UpdateStudentAccountRequest(true))).EnsureSuccessStatusCode();

        (await anonymous.SignInAsync("ana@info.uaic.ro")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AManagersId_When_Deactivating_Then_Returns404AndChangesNothing()
    {
        var manager = await _factory.AddAccountAsync("manager@canteen.example", AccountRole.Manager);

        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StudentAccount(manager.Id), new UpdateStudentAccountRequest(false));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.NotFound");
        (await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == manager.Id))).IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Given_NoIsActive_When_Updating_Then_Returns400IsActiveRequired()
    {
        var student = await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student);

        var response = await _admin.PutAsJsonAsync(ApiClientExtensions.StudentAccount(student.Id), new { });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.IsActiveRequired");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
