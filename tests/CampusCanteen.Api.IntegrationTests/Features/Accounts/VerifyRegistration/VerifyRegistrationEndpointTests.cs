using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Accounts.VerifyRegistration;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.VerifyRegistration;

public sealed class VerifyRegistrationEndpointTests : IAsyncLifetime, IDisposable
{
    private const string Email = "ana@info.uaic.ro";
    private const string Password = "correct-horse";

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;
    private string _code = "";

    public VerifyRegistrationEndpointTests() => _client = _factory.CreateClient();

    public async Task InitializeAsync()
    {
        (await _client.PostAsJsonAsync(ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana Pop", Password)))
            .EnsureSuccessStatusCode();
        _code = _factory.LatestCodeFor(Email)!;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_TheEmailedCode_When_Verifying_Then_Returns201MakesTheStudentAndRemovesTheSignUp()
    {
        var response = await VerifyAsync(_code);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<AccountResponse>();
        body.Should().BeEquivalentTo(new { Email, Name = "Ana Pop", Role = "Student" });
        var account = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync());
        account.Id.Should().Be(body!.Id);
        account.Role.Should().Be(AccountRole.Student);
        (await _factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_TheEmailedCode_When_Verifying_Then_DoesNotSignInButThePasswordThenDoes()
    {
        await VerifyAsync(_code);

        var me = await _client.GetAsync(ApiClientExtensions.Me);
        var signIn = await _client.SignInAsync(Email, Password);

        me.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        signIn.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ASignUpNotVerified_When_SigningIn_Then_Returns401InvalidCredentials()
    {
        var response = await _client.SignInAsync(Email, Password);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.InvalidCredentials");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_AWrongCode_When_Verifying_Then_Returns422AndSavesTheAttempt()
    {
        var response = await VerifyAsync(Wrong());

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeWrong");
        (await StoredAsync()).FailedAttempts.Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_FiveWrongCodes_When_TheRightOneComes_Then_Returns422AttemptsExceededAndMakesNoAccount()
    {
        _ = await VerifyAsync(Wrong());
        _ = await VerifyAsync(Wrong());
        _ = await VerifyAsync(Wrong());
        _ = await VerifyAsync(Wrong());
        var fifth = await VerifyAsync(Wrong());

        var response = await VerifyAsync(_code);

        (await fifth.ReadProblemCodeAsync()).Should().Be("Account.CodeAttemptsExceeded");
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeAttemptsExceeded");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_FifteenMinutesPassed_When_Verifying_Then_Returns422CodeExpired()
    {
        _factory.Clock.Advance(TimeSpan.FromMinutes(15));

        var response = await VerifyAsync(_code);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeExpired");
        (await StoredAsync()).FailedAttempts.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_AnEmailWithNoSignUp_When_Verifying_Then_Returns404RegistrationNotFound()
    {
        var response = await _client.PostAsJsonAsync(ApiClientExtensions.RegisterVerify, new VerifyRegistrationRequest("bob@info.uaic.ro", _code));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.RegistrationNotFound");
        (await StoredAsync()).FailedAttempts.Should().Be(0);
    }

    [Fact]
    public async Task Given_NoEmail_When_Verifying_Then_Returns400EmailRequired()
    {
        var response = await _client.PostAsJsonAsync(ApiClientExtensions.RegisterVerify, new VerifyRegistrationRequest(null, _code));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.EmailRequired");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private Task<HttpResponseMessage> VerifyAsync(string code) =>
        _client.PostAsJsonAsync(ApiClientExtensions.RegisterVerify, new VerifyRegistrationRequest(Email, code));

    /// <summary>A six-digit code that is not the emailed one.</summary>
    private string Wrong() => _code == "000000" ? "111111" : "000000";

    private Task<PendingRegistration> StoredAsync() =>
        _factory.InDatabaseAsync(db => db.PendingRegistrations.AsNoTracking().SingleAsync());
}
