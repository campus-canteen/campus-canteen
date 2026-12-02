using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.SendRegistrationCode;

public sealed class SendRegistrationCodeEndpointTests : IDisposable
{
    private const string Email = "ana@info.uaic.ro";

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public SendRegistrationCodeEndpointTests() => _client = _factory.CreateClient();

    private DateTime Now => _factory.Clock.GetUtcNow().UtcDateTime;

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ANewUniversityEmail_When_AskingForACode_Then_Returns202EmailsTheCodeAndStoresOnlyHashes()
    {
        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(" Ana@Info.UAIC.ro ", " Ana Pop ", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var body = await response.Content.ReadFromJsonAsync<SendRegistrationCodeResponse>();
        body.Should().Be(new SendRegistrationCodeResponse(Email, Now.AddMinutes(15), Now.AddSeconds(60)));
        var code = _factory.LatestCodeFor(Email);
        code.Should().MatchRegex("^[0-9]{6}$");
        (await response.Content.ReadAsStringAsync()).Should().NotContain(code);
        var stored = await _factory.InDatabaseAsync(db => db.PendingRegistrations.AsNoTracking().SingleAsync());
        stored.Email.Should().Be(Email);
        stored.Name.Should().Be("Ana Pop");
        stored.PasswordHash.Should().NotContain("correct-horse");
        stored.CodeHash.Should().NotContain(code);
        (await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R23")]
    public async Task Given_AnEmailOfAnotherDomain_When_AskingForACode_Then_Returns400AndSendsAndStoresNothing()
    {
        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest("ana@student.example", "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.EmailDomainNotAllowed");
        _factory.LatestCodeFor("ana@student.example").Should().BeNull();
        (await _factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_AnEmailWithAnAccount_When_AskingForACode_Then_Returns409AndSendsNothing()
    {
        await _factory.AddAccountAsync(Email, AccountRole.Student);

        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.EmailTaken");
        _factory.LatestCodeFor(Email).Should().BeNull();
        (await _factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ACodeSentJustNow_When_AskingAgain_Then_Returns429AndKeepsTheFirstCode()
    {
        await AskAsync();
        var first = await StoredAsync();
        _factory.Clock.Advance(TimeSpan.FromSeconds(30));

        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana Two", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeResendTooSoon");
        (await StoredAsync()).Should().BeEquivalentTo(first);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ACodeSentAMinuteAgo_When_AskingAgain_Then_Returns202AndRenewsTheSameSignUp()
    {
        await AskAsync();
        var first = await StoredAsync();
        _factory.Clock.Advance(TimeSpan.FromSeconds(60));

        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana Two", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var renewed = await StoredAsync();
        renewed.Id.Should().Be(first.Id);
        renewed.Name.Should().Be("Ana Two");
        renewed.SentAtUtc.Should().Be(Now);
        renewed.CodeHash.Should().NotBe(first.CodeHash);
    }

    [Fact]
    public async Task Given_AMailServerThatCannotBeReached_When_AskingForACode_Then_Returns503AndStoresNothing()
    {
        using var factory = new CanteenApiFactory(("Email:Mode", "Smtp"), ("Email:Smtp:Host", "127.0.0.1"), ("Email:Smtp:Port", "9"), ("Email:Smtp:EnableSsl", "false"));
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.ReadProblemCodeAsync()).Should().Be("Email.SendFailed");
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task AskAsync() =>
        (await _client.PostAsJsonAsync(ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse")))
            .EnsureSuccessStatusCode();

    private Task<PendingRegistration> StoredAsync() =>
        _factory.InDatabaseAsync(db => db.PendingRegistrations.AsNoTracking().SingleAsync());
}
