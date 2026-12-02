namespace CampusCanteen.Api.IntegrationTests.Features.Auth.SignOut;

public sealed class SignOutEndpointTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public SignOutEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_ASignedInStudent_When_SigningOut_Then_Returns204AndMeNeedsASignInAgain()
    {
        await _factory.RegisterStudentAsync(_client, "ana@info.uaic.ro");
        await _client.SignInAsync("ana@info.uaic.ro");

        var response = await _client.PostAsync(ApiClientExtensions.SignOut, content: null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _client.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(1, "signing out deletes nothing");
    }

    [Fact]
    public async Task Given_NobodySignedIn_When_SigningOut_Then_StillReturns204()
    {
        var response = await _client.PostAsync(ApiClientExtensions.SignOut, content: null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
