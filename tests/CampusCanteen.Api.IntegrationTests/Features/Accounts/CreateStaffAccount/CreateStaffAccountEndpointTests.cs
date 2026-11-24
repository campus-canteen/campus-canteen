using CampusCanteen.Api.Features.Accounts.CreateStaffAccount;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.CreateStaffAccount;

public sealed class CreateStaffAccountEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _admin = null!;

    public async Task InitializeAsync() => _admin = await _factory.CreateClientAsAsync(AccountRole.Administrator);

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AValidCounterStaffAccount_When_Creating_Then_Returns201AndThePersonCanSignIn()
    {
        var response = await _admin.PostAsJsonAsync(
            ApiClientExtensions.Staff, new CreateStaffAccountRequest("Cook@Canteen.Example", "Ion Cook", "first-password", "CounterStaff"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<StaffAccountResponse>();
        body!.Email.Should().Be("cook@canteen.example");
        body.Role.Should().Be("CounterStaff");
        body.IsActive.Should().BeTrue();
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == body.Id));
        stored.Role.Should().Be(AccountRole.CounterStaff);
        stored.PasswordHash.Should().NotContain("first-password");
        using var cook = _factory.CreateClient();
        (await cook.SignInAsync("cook@canteen.example", "first-password")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData("Student")]
    [InlineData("Administrator")]
    [InlineData(null)]
    public async Task Given_ARoleThatIsNotStaff_When_Creating_Then_Returns400RoleNotStaffAndStoresNothing(string? role)
    {
        var response = await _admin.PostAsJsonAsync(
            ApiClientExtensions.Staff, new CreateStaffAccountRequest("x@canteen.example", "X", "long-enough", role));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.RoleNotStaff");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_AStudentHasTheEmail_When_Creating_Then_Returns409EmailTaken()
    {
        await _factory.AddAccountAsync("ana@student.example", AccountRole.Student);

        var response = await _admin.PostAsJsonAsync(
            ApiClientExtensions.Staff, new CreateStaffAccountRequest("ANA@student.example", "Ana", "long-enough", "Manager"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.EmailTaken");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync(a => a.Role == AccountRole.Manager))).Should().Be(0);
    }

    [Fact]
    public async Task Given_AShortPassword_When_Creating_Then_Returns400PasswordTooShort()
    {
        var response = await _admin.PostAsJsonAsync(
            ApiClientExtensions.Staff, new CreateStaffAccountRequest("x@canteen.example", "X", "short", "Manager"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.PasswordTooShort");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(1);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
