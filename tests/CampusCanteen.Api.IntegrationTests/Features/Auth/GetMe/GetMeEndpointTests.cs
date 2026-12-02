using CampusCanteen.Api.Features.Accounts.Shared;

namespace CampusCanteen.Api.IntegrationTests.Features.Auth.GetMe;

public sealed class GetMeEndpointTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetMeEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_NoCookie_When_GettingMe_Then_Returns401SignInRequiredAsProblemDetails()
    {
        var response = await _client.GetAsync(ApiClientExtensions.Me);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        (await response.ReadProblemCodeAsync()).Should().Be("Auth.SignInRequired");
    }

    [Fact]
    public async Task Given_ACookieThatWasTamperedWith_When_GettingMe_Then_Returns401()
    {
        _client.DefaultRequestHeaders.Add("Cookie", "CampusCanteen.Auth=not-a-real-ticket");

        var response = await _client.GetAsync(ApiClientExtensions.Me);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Auth.SignInRequired");
    }

    [Fact]
    public async Task Given_ASignedInStudent_When_GettingMe_Then_Returns200WithTheStoredAccount()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");
        await _client.SignInAsync("ana@info.uaic.ro");

        var response = await _client.GetAsync(ApiClientExtensions.Me);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccountResponse>();
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync());
        body.Should().BeEquivalentTo(new { stored.Id, stored.Email, stored.Name, Role = "Student" });
    }

    [Fact]
    public async Task Given_NoRequestForMoreThan14Days_When_GettingMe_Then_Returns401BecauseTheSignInExpired()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");
        await _client.SignInAsync("ana@info.uaic.ro");
        _factory.Clock.Advance(TimeSpan.FromDays(14) + TimeSpan.FromMinutes(1));

        var response = await _client.GetAsync(ApiClientExtensions.Me);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Auth.SignInRequired");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_TheAccountWasDeletedAfterSignIn_When_GettingMe_Then_Returns401AndTheSessionEnded()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");
        await _client.SignInAsync("ana@info.uaic.ro");
        await _factory.InDatabaseAsync(db => db.Accounts.ExecuteDeleteAsync());

        var response = await _client.GetAsync(ApiClientExtensions.Me);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Auth.SignInRequired");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
