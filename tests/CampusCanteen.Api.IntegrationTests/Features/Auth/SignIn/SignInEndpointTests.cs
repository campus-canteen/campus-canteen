using CampusCanteen.Api.Features.Accounts.Shared;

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
        await _client.RegisterStudentAsync("ana@student.example");

        var response = await _client.SignInAsync("ANA@Student.Example");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccountResponse>();
        body!.Role.Should().Be("Student");
        var me = await _client.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me);
        me.Should().BeEquivalentTo(body);
    }

    [Fact]
    public async Task Given_RightCredentials_When_SigningIn_Then_TheCookieIsHttpOnlyAndSameSiteStrict()
    {
        await _client.RegisterStudentAsync("ana@student.example");
        using var raw = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var response = await raw.SignInAsync("ana@student.example");

        var cookie = response.Headers.GetValues("Set-Cookie").Should().ContainSingle().Subject;
        cookie.Should().StartWith("CampusCanteen.Auth=")
            .And.ContainEquivalentOf("httponly")
            .And.ContainEquivalentOf("samesite=strict");
    }

    [Fact]
    public async Task Given_WrongPassword_When_SigningIn_Then_Returns401InvalidCredentialsWithoutACookie()
    {
        await _client.RegisterStudentAsync("ana@student.example");

        var response = await _client.SignInAsync("ana@student.example", "wrong-password");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.InvalidCredentials");
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
        (await _client.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Given_UnknownEmail_When_SigningIn_Then_Returns401WithTheSameCode()
    {
        var response = await _client.SignInAsync("nobody@student.example");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.InvalidCredentials");
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
