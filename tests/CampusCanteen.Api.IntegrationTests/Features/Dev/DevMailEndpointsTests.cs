using CampusCanteen.Api.Common.Email;
using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

using Microsoft.AspNetCore.Hosting;

namespace CampusCanteen.Api.IntegrationTests.Features.Dev;

/// <summary>The Development-only route that reads a sign-up code back for Newman and the end-to-end tests (D53).</summary>
public sealed class DevMailEndpointsTests : IDisposable
{
    private const string Email = "ana@info.uaic.ro";
    private const string Route = "/api/v1/dev/mail/latest-code";

    private readonly CanteenApiFactory _development = new((WebHostDefaults.EnvironmentKey, "Development"));

    [Fact]
    public async Task Given_DevelopmentAndACodeSent_When_ReadingTheLatestCode_Then_Returns200WithTheEmailedCode()
    {
        using var client = _development.CreateClient();
        await client.PostAsJsonAsync(ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        var response = await client.GetAsync($"{Route}?to=ANA@info.uaic.ro");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<LatestCode>();
        body!.To.Should().Be(Email);
        body.Code.Should().Be(_development.LatestCodeFor(Email)).And.MatchRegex("^[0-9]{6}$");
        body.SentAt.Should().BeCloseTo(_development.Clock.GetUtcNow().UtcDateTime, TimeSpan.FromSeconds(1));
        (await _development.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_DevelopmentAndNoCodeSent_When_ReadingTheLatestCode_Then_Returns404NoMail()
    {
        using var client = _development.CreateClient();

        var response = await client.GetAsync($"{Route}?to={Email}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Dev.NoMail");
    }

    [Fact]
    public async Task Given_DevelopmentAndNoAddress_When_ReadingTheLatestCode_Then_Returns400ToRequired()
    {
        using var client = _development.CreateClient();

        var response = await client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Dev.ToRequired");
    }

    [Fact]
    public async Task Given_AnEnvironmentOtherThanDevelopment_When_ReadingTheLatestCode_Then_TheRouteDoesNotExist()
    {
        using var testing = new CanteenApiFactory();
        using var client = testing.CreateClient();
        await client.PostAsJsonAsync(ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        var response = await client.GetAsync($"{Route}?to={Email}");

        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeOrNullAsync()).Should().NotStartWith("Dev.");
    }

    public void Dispose() => _development.Dispose();
}
