using CampusCanteen.Api.Features.Accounts.ResetPassword;
using CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.ResetPassword;

/// <summary>R25 (D58): the emailed code sets a new password; every refusal of an email answers as a wrong code.</summary>
public sealed class ResetPasswordEndpointTests : IDisposable
{
    private const string Email = "ana@info.uaic.ro";
    private const string NewPassword = "a-new-password";

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public ResetPasswordEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_TheEmailedCode_When_Resetting_Then_Returns204RemovesTheResetAndOnlyTheNewPasswordSignsIn()
    {
        var code = await AskForACodeAsync();

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordReset, new ResetPasswordRequest(Email, code, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.PendingPasswordResets.CountAsync())).Should().Be(0);
        (await _client.SignInAsync(Email, CanteenApiFactoryBase.TestPassword)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _client.SignInAsync(Email, NewPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AStudentSignedInElsewhere_When_ResettingThePassword_Then_ThatSessionEndsAndThisRequestDoesNotSignIn()
    {
        using var otherSession = _factory.CreateClient();
        var code = await AskForACodeAsync();
        (await otherSession.SignInAsync(Email, CanteenApiFactoryBase.TestPassword)).EnsureSuccessStatusCode();

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordReset, new ResetPasswordRequest(Email, code, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await otherSession.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _client.GetAsync(ApiClientExtensions.Me)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AWrongCode_When_Resetting_Then_Returns422CodeWrongAndSavesTheCountedAttempt()
    {
        await AskForACodeAsync();

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordReset, new ResetPasswordRequest(Email, "000000", NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeWrong");
        var reset = await _factory.InDatabaseAsync(db => db.PendingPasswordResets.AsNoTracking().SingleAsync());
        reset.FailedAttempts.Should().Be(1);
        (await _client.SignInAsync(Email, CanteenApiFactoryBase.TestPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AnExpiredCode_When_Resetting_Then_Returns422CodeExpired()
    {
        var code = await AskForACodeAsync();
        _factory.Clock.Advance(TimeSpan.FromMinutes(15));

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordReset, new ResetPasswordRequest(Email, code, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeExpired");
        (await _factory.InDatabaseAsync(db => db.PendingPasswordResets.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AnUnknownEmail_When_Resetting_Then_Returns422CodeWrongAsForAWrongCode()
    {
        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordReset, new ResetPasswordRequest("nobody@info.uaic.ro", "123456", NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeWrong");
        (await _factory.InDatabaseAsync(db => db.PendingPasswordResets.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AStudentWithNoCodeAskedFor_When_Resetting_Then_Returns422CodeWrongAndKeepsThePassword()
    {
        await _factory.AddAccountAsync(Email, AccountRole.Student);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordReset, new ResetPasswordRequest(Email, "123456", NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeWrong");
        (await _client.SignInAsync(Email, CanteenApiFactoryBase.TestPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AManager_When_Resetting_Then_Returns422CodeWrongAndKeepsThePassword()
    {
        await _factory.AddAccountAsync("manager@canteen.example", AccountRole.Manager);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordReset, new ResetPasswordRequest("manager@canteen.example", "123456", NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeWrong");
        (await _client.SignInAsync("manager@canteen.example", CanteenApiFactoryBase.TestPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [Trait("Rule", "R15")]
    [InlineData("short", "Account.PasswordTooShort")]
    [InlineData(null, "Account.PasswordTooShort")]
    public async Task Given_ANewPasswordOutsideR15_When_Resetting_Then_Returns400AndCountsNoAttempt(string? password, string code)
    {
        await AskForACodeAsync();

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.PasswordReset, new ResetPasswordRequest(Email, "000000", password));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(code);
        var reset = await _factory.InDatabaseAsync(db => db.PendingPasswordResets.AsNoTracking().SingleAsync());
        reset.FailedAttempts.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_ALockedSignIn_When_ResettingThePassword_Then_TheNewPasswordSignsInAtOnce()
    {
        var code = await AskForACodeAsync();
        for (var i = 0; i < 5; i++)
        {
            await _client.SignInAsync(Email, "wrong-password");
        }

        (await _client.SignInAsync(Email, CanteenApiFactoryBase.TestPassword)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);

        (await _client.PostAsJsonAsync(ApiClientExtensions.PasswordReset, new ResetPasswordRequest(Email, code, NewPassword)))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        var response = await _client.SignInAsync(Email, NewPassword);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<string?> AskForACodeAsync()
    {
        await _factory.AddAccountAsync(Email, AccountRole.Student);
        (await _client.PostAsJsonAsync(ApiClientExtensions.PasswordResetCode, new SendPasswordResetCodeRequest(Email))).EnsureSuccessStatusCode();
        return _factory.LatestCodeFor(Email);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
