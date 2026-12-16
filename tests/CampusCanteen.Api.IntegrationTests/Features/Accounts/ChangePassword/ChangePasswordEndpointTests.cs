using CampusCanteen.Api.Features.Accounts.ChangePassword;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.ChangePassword;

/// <summary>R26 (D58): every role changes its own password; the other sessions of the account end, this one stays.</summary>
public sealed class ChangePasswordEndpointTests : IAsyncLifetime, IDisposable
{
    private const string NewPassword = "a-new-password";

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _student = null!;
    private Guid _studentId;

    public async Task InitializeAsync()
    {
        _student = await _factory.CreateStudentAsync();
        _studentId = await _student.AccountIdAsync();
    }

    [Fact]
    [Trait("Rule", "R26")]
    public async Task Given_TheRightCurrentPassword_When_Changing_Then_Returns204AndOnlyTheNewPasswordSignsIn()
    {
        var before = await StoredAsync();

        var response = await _student.PutAsJsonAsync(ApiClientExtensions.MyPassword, new ChangePasswordRequest(CanteenApiFactoryBase.TestPassword, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var after = await StoredAsync();
        after.SecurityStamp.Should().NotBe(before.SecurityStamp);
        after.PasswordHash.Should().NotBe(before.PasswordHash);
        using var other = _factory.CreateClient();
        (await other.SignInAsync(after.Email, CanteenApiFactoryBase.TestPassword)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await other.SignInAsync(after.Email, NewPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R26")]
    public async Task Given_TwoSessionsOfOneAccount_When_OneChangesThePassword_Then_TheOtherEndsAndThisOneStays()
    {
        using var otherSession = _factory.CreateClient();
        (await otherSession.SignInAsync((await StoredAsync()).Email, CanteenApiFactoryBase.TestPassword)).EnsureSuccessStatusCode();

        var response = await _student.PutAsJsonAsync(ApiClientExtensions.MyPassword, new ChangePasswordRequest(CanteenApiFactoryBase.TestPassword, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _student.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me))!.Id.Should().Be(_studentId);
        var other = await otherSession.GetAsync(ApiClientExtensions.Me);
        other.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await other.ReadProblemCodeAsync()).Should().Be("Auth.SignInRequired");
    }

    [Fact]
    [Trait("Rule", "R26")]
    public async Task Given_AnAdministrator_When_ChangingItsPassword_Then_Returns204AndKeepsItsTotpSecret()
    {
        using var admin = await _factory.CreateClientAsAsync(AccountRole.Administrator);
        var adminId = await admin.AccountIdAsync();

        var response = await admin.PutAsJsonAsync(ApiClientExtensions.MyPassword, new ChangePasswordRequest(CanteenApiFactoryBase.TestPassword, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == adminId));
        stored.TotpSecret.Should().Be(CanteenApiFactoryBase.TestTotpSecret);
        (await admin.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R26")]
    public async Task Given_AWrongCurrentPassword_When_Changing_Then_Returns422AndChangesNothing()
    {
        var before = await StoredAsync();

        var response = await _student.PutAsJsonAsync(ApiClientExtensions.MyPassword, new ChangePasswordRequest("not-the-password", NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CurrentPasswordWrong");
        var after = await StoredAsync();
        after.PasswordHash.Should().Be(before.PasswordHash);
        after.SecurityStamp.Should().Be(before.SecurityStamp);
    }

    [Theory]
    [Trait("Rule", "R15")]
    [InlineData("short", "Account.PasswordTooShort")]
    [InlineData(null, "Account.PasswordTooShort")]
    public async Task Given_ANewPasswordR15Refuses_When_Changing_Then_Returns400AndChangesNothing(string? password, string code)
    {
        var before = await StoredAsync();

        var response = await _student.PutAsJsonAsync(ApiClientExtensions.MyPassword, new ChangePasswordRequest(CanteenApiFactoryBase.TestPassword, password));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(code);
        (await StoredAsync()).SecurityStamp.Should().Be(before.SecurityStamp);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_ANewPasswordOf129Characters_When_Changing_Then_Returns400PasswordTooLong()
    {
        var response = await _student.PutAsJsonAsync(
            ApiClientExtensions.MyPassword, new ChangePasswordRequest(CanteenApiFactoryBase.TestPassword, new string('x', 129)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.PasswordTooLong");
        (await StoredAsync()).PasswordHash.Should().NotBeNullOrEmpty();
    }

    private Task<Account> StoredAsync() =>
        _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == _studentId));

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FiveWrongCurrentPasswords_When_ChangingWithTheRightOne_Then_Returns429WithRetryAfterAndKeepsThePassword()
    {
        var before = await StoredAsync();
        await WrongCurrentPasswordsAsync(5);

        var response = await _student.PutAsJsonAsync(ApiClientExtensions.MyPassword, new ChangePasswordRequest(CanteenApiFactoryBase.TestPassword, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.TooManySignIns");
        response.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromMinutes(15));
        (await StoredAsync()).PasswordHash.Should().Be(before.PasswordHash);
    }

    private async Task WrongCurrentPasswordsAsync(int times)
    {
        for (var i = 0; i < times; i++)
        {
            (await _student.PutAsJsonAsync(ApiClientExtensions.MyPassword, new ChangePasswordRequest("not-the-password", NewPassword)))
                .StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        }
    }
}
