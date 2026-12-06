using CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.SendPasswordResetCode;

/// <summary>R25 (D58): a code only for a student, the same 202 with no body for every email of the right shape.</summary>
public sealed class SendPasswordResetCodeEndpointTests : IDisposable
{
    private const string Email = "ana@info.uaic.ro";

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public SendPasswordResetCodeEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AStudent_When_AskingForAResetCode_Then_Returns202WithNoBodyKeepsAResetAndEmailsTheCode()
    {
        var student = await _factory.AddAccountAsync(Email, AccountRole.Student);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest(" ANA@info.uaic.ro ", "ro"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        var reset = await _factory.InDatabaseAsync(db => db.PendingPasswordResets.AsNoTracking().SingleAsync());
        reset.AccountId.Should().Be(student.Id);
        reset.ExpiresAtUtc.Should().Be(_factory.Clock.GetUtcNow().UtcDateTime.AddMinutes(15));
        _factory.LatestCodeFor(Email).Should().MatchRegex("^[0-9]{6}$");
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AnUnknownEmail_When_AskingForAResetCode_Then_AnswersAsForAStudentAndSendsNothing()
    {
        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest("nobody@info.uaic.ro"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.PendingPasswordResets.CountAsync())).Should().Be(0);
        _factory.LatestCodeFor("nobody@info.uaic.ro").Should().BeNull();
    }

    [Theory]
    [Trait("Rule", "R25")]
    [InlineData("manager@canteen.example", AccountRole.Manager)]
    [InlineData("counter@canteen.example", AccountRole.CounterStaff)]
    [InlineData("admin@canteen.example", AccountRole.Administrator)]
    public async Task Given_AStaffOrAdministratorEmail_When_AskingForAResetCode_Then_AnswersAsForAStudentAndSendsNothing(string email, AccountRole role)
    {
        await _factory.AddAccountAsync(email, role);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest(email));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.PendingPasswordResets.CountAsync())).Should().Be(0);
        _factory.LatestCodeFor(email).Should().BeNull();
    }

    [Theory]
    [Trait("Rule", "R25")]
    [InlineData(null, "Account.EmailRequired")]
    [InlineData("not-an-email", "Account.EmailInvalid")]
    public async Task Given_AMissingOrMalformedEmail_When_AskingForAResetCode_Then_Returns400WithItsCode(string? email, string code)
    {
        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest(email));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(code);
        (await _factory.InDatabaseAsync(db => db.PendingPasswordResets.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_ACodeSentAMomentAgo_When_AskingAgain_Then_Returns202AndKeepsTheFirstCode()
    {
        await _factory.AddAccountAsync(Email, AccountRole.Student);
        (await _client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest(Email))).EnsureSuccessStatusCode();
        var first = await _factory.InDatabaseAsync(db => db.PendingPasswordResets.AsNoTracking().SingleAsync());
        _factory.Clock.Advance(TimeSpan.FromSeconds(30));

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest(Email));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var stored = await _factory.InDatabaseAsync(db => db.PendingPasswordResets.AsNoTracking().SingleAsync());
        stored.CodeHash.Should().Be(first.CodeHash);
        stored.SentAtUtc.Should().Be(first.SentAtUtc);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_ACodeSentAMinuteAgo_When_AskingAgain_Then_Returns202AndRenewsTheSameReset()
    {
        await _factory.AddAccountAsync(Email, AccountRole.Student);
        (await _client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest(Email))).EnsureSuccessStatusCode();
        var first = await _factory.InDatabaseAsync(db => db.PendingPasswordResets.AsNoTracking().SingleAsync());
        _factory.Clock.Advance(TimeSpan.FromSeconds(60));

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest(Email));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var renewed = await _factory.InDatabaseAsync(db => db.PendingPasswordResets.AsNoTracking().SingleAsync());
        renewed.Id.Should().Be(first.Id);
        renewed.CodeHash.Should().NotBe(first.CodeHash);
        renewed.SentAtUtc.Should().Be(_factory.Clock.GetUtcNow().UtcDateTime);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AMailServerThatCannotBeReached_When_AskingForAResetCode_Then_Returns202AndStoresNothing()
    {
        using var factory = new CanteenApiFactory(("Email:Mode", "Smtp"), ("Email:Smtp:Host", "127.0.0.1"), ("Email:Smtp:Port", "9"), ("Email:Smtp:Security", "None"));
        using var client = factory.CreateClient();
        await factory.AddAccountAsync(Email, AccountRole.Student);

        var response = await client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest(Email));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await factory.InDatabaseAsync(db => db.PendingPasswordResets.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
