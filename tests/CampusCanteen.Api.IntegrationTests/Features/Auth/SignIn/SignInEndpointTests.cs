using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Mvc.Testing;

namespace CampusCanteen.Api.IntegrationTests.Features.Auth.SignIn;

public sealed class SignInEndpointTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public SignInEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_ARegisteredStudent_When_SigningInWithEmailInOtherCase_Then_Returns200WithTheAccountAndMeWorks()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");

        var response = await _client.SignInAsync("ANA@Info.UAIC.ro");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccountResponse>();
        body!.Role.Should().Be("Student");
        var me = await _client.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me);
        me.Should().BeEquivalentTo(body);
    }

    [Fact]
    public async Task Given_RightCredentials_When_SigningIn_Then_TheCookieIsHttpOnlyAndSameSiteStrict()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");
        using var raw = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var response = await raw.SignInAsync("ana@info.uaic.ro");

        var cookie = response.Headers.GetValues("Set-Cookie").Should().ContainSingle().Subject;
        cookie.Should().StartWith("CampusCanteen.Auth=")
            .And.ContainEquivalentOf("httponly")
            .And.ContainEquivalentOf("samesite=strict");
    }

    [Fact]
    public async Task Given_WrongPassword_When_SigningIn_Then_Returns401InvalidCredentialsWithoutACookie()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");

        var response = await _client.SignInAsync("ana@info.uaic.ro", "wrong-password");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.InvalidCredentials");
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
        (await _client.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Rule", "R17")]
    public async Task Given_AnAdministratorWithoutItsCode_When_SigningIn_Then_Returns401CodeRequiredWithoutACookie()
    {
        await _factory.AddAccountAsync("admin@canteen.example", AccountRole.Administrator);

        var response = await _client.SignInAsync("admin@canteen.example", CanteenApiFactoryBase.TestPassword);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeRequired");
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
        (await _client.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Rule", "R17")]
    public async Task Given_AnAdministratorWithACodeFromTwoStepsAgo_When_SigningIn_Then_Returns401CodeRequired()
    {
        await _factory.AddAccountAsync("admin@canteen.example", AccountRole.Administrator);
        var oldCode = _factory.CurrentCode();
        _factory.Clock.Advance(TimeSpan.FromSeconds(60));

        var response = await _client.SignInAsync("admin@canteen.example", CanteenApiFactoryBase.TestPassword, oldCode);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeRequired");
    }

    [Fact]
    [Trait("Rule", "R17")]
    public async Task Given_AnAdministratorWithTheCodeOfNow_When_SigningIn_Then_Returns200AndMeIsTheAdministrator()
    {
        await _factory.AddAccountAsync("admin@canteen.example", AccountRole.Administrator);

        var response = await _client.SignInAsync("admin@canteen.example", CanteenApiFactoryBase.TestPassword, _factory.CurrentCode());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await _client.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me))!.Role.Should().Be("Administrator");
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_ADeactivatedStaffAccount_When_SigningInWithItsRightPassword_Then_Returns401InvalidCredentials()
    {
        var account = await _factory.AddAccountAsync("cook@canteen.example", AccountRole.CounterStaff);
        await _factory.InDatabaseAsync(db =>
            db.Accounts.Where(a => a.Id == account.Id).ExecuteUpdateAsync(set => set.SetProperty(a => a.IsActive, false)));

        var response = await _client.SignInAsync("cook@canteen.example", CanteenApiFactoryBase.TestPassword);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.InvalidCredentials");
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
    }

    [Fact]
    public async Task Given_UnknownEmail_When_SigningIn_Then_Returns401WithTheSameCode()
    {
        var response = await _client.SignInAsync("nobody@info.uaic.ro");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.InvalidCredentials");
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FiveWrongPasswords_When_SigningInWithTheRightOne_Then_Returns429TooManySignInsWithRetryAfterAndNoCookie()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");
        await FailAsync("ana@info.uaic.ro", 5);

        var response = await _client.SignInAsync("ana@info.uaic.ro");

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.TooManySignIns");
        response.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromMinutes(15));
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_ALockedEmail_When_TheOldestWrongSignInIs15MinutesOld_Then_TheRightPasswordSignsIn()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");
        await FailAsync("ana@info.uaic.ro", 5);
        _factory.Clock.Advance(TimeSpan.FromMinutes(14));
        (await _client.SignInAsync("ana@info.uaic.ro")).Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromMinutes(1));

        _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var response = await _client.SignInAsync("ana@info.uaic.ro");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_ALockedEmail_When_AnotherEmailSignsIn_Then_ItIsNotLocked()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");
        await FailAsync("ana@info.uaic.ro", 5);
        await _factory.AddAccountAsync("manager@canteen.example", AccountRole.Manager);

        var response = await _client.SignInAsync("manager@canteen.example");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_TheAddressLimitReachedWithManyEmails_When_AnyEmailSignsIn_Then_Returns429()
    {
        using var factory = new CanteenApiFactory(("Canteen:SignInFailuresPerAddress", "3"));
        using var client = factory.CreateClient();
        await factory.AddAccountAsync("manager@canteen.example", AccountRole.Manager);
        await FailOnceEachAsync(client, "a@canteen.example", "b@canteen.example", "c@canteen.example");

        var response = await client.SignInAsync("manager@canteen.example");

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.TooManySignIns");
    }

    private static async Task FailOnceEachAsync(HttpClient client, params string[] emails)
    {
        foreach (var email in emails)
        {
            (await client.SignInAsync(email, "wrong-password")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }

    private async Task FailAsync(string email, int times)
    {
        for (var i = 0; i < times; i++)
        {
            (await _client.SignInAsync(email, "wrong-password")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
