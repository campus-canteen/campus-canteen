using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Auth.SignIn;
using CampusCanteen.Domain.Accounts;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Auth.SignIn;

public class SignInHandlerTests
{
    /// <summary>The RFC 6238 test key's code at its first test time, Unix second 59.</summary>
    private const string AdminCode = "287082";

    private readonly FakeAccountRepository _accounts = new(
        AccountBuilder.With("manager@canteen.example", AccountRole.Manager),
        AccountBuilder.With("admin@canteen.example", AccountRole.Administrator),
        AccountBuilder.Deactivated("former@canteen.example", AccountRole.CounterStaff));

    private const string Address = "10.0.0.7";

    private readonly TestClock _clock = TestClock.AtUtc(DateTimeOffset.FromUnixTimeSeconds(59));
    private readonly SignInThrottle _throttle;

    public SignInHandlerTests() => _throttle = new SignInThrottle(_clock, Options.Create(new CanteenOptions()));

    private SignInHandler Handler => new(_accounts, new FakePasswordHasher(), new TotpCodes(_clock), _throttle);

    private async Task FailAsync(string email, int times, string? code = null)
    {
        for (var i = 0; i < times; i++)
        {
            await Handler.HandleAsync(new SignInCommand(email, "wrong-password", code, Address), CancellationToken.None);
        }
    }

    private async Task WrongAdministratorCodesAsync(int times)
    {
        for (var i = 0; i < times; i++)
        {
            await Handler.HandleAsync(new SignInCommand("admin@canteen.example", AccountBuilder.Password, "000000", Address), CancellationToken.None);
        }
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_ADeactivatedAccountAndItsRightPassword_When_SigningIn_Then_ReturnsInvalidCredentials()
    {
        var result = await Handler.HandleAsync(new SignInCommand("former@canteen.example", AccountBuilder.Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.InvalidCredentials");
    }

    [Fact]
    [Trait("Rule", "R17")]
    public async Task Given_AnAdministratorWithTheRightCode_When_SigningIn_Then_ReturnsTheAccount()
    {
        var result = await Handler.HandleAsync(new SignInCommand("admin@canteen.example", AccountBuilder.Password, AdminCode), CancellationToken.None);

        result.Value.Account.Role.Should().Be("Administrator");
    }

    [Theory]
    [Trait("Rule", "R17")]
    [InlineData(null)]
    [InlineData("000000")]
    public async Task Given_AnAdministratorWithoutTheRightCode_When_SigningIn_Then_ReturnsCodeRequired(string? code)
    {
        var result = await Handler.HandleAsync(new SignInCommand("admin@canteen.example", AccountBuilder.Password, code), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeRequired");
    }

    [Fact]
    [Trait("Rule", "R17")]
    public async Task Given_AnAdministratorWithTheRightCodeButAWrongPassword_When_SigningIn_Then_ReturnsInvalidCredentials()
    {
        var result = await Handler.HandleAsync(new SignInCommand("admin@canteen.example", "wrong-password", AdminCode), CancellationToken.None);

        result.Error.Code.Should().Be("Account.InvalidCredentials");
    }

    [Fact]
    [Trait("Rule", "R17")]
    public async Task Given_AnotherRoleWithAnyCode_When_SigningIn_Then_TheCodeIsIgnored()
    {
        var result = await Handler.HandleAsync(new SignInCommand("manager@canteen.example", AccountBuilder.Password, "not-a-code"), CancellationToken.None);

        result.Value.Account.Role.Should().Be("Manager");
    }

    [Fact]
    public async Task Given_RightEmailInOtherCaseAndRightPassword_When_SigningIn_Then_ReturnsTheAccountWithItsRole()
    {
        var result = await Handler.HandleAsync(new SignInCommand(" MANAGER@canteen.example ", AccountBuilder.Password), CancellationToken.None);

        result.Value.Account.Id.Should().Be(_accounts.Accounts[0].Id);
        result.Value.Account.Email.Should().Be("manager@canteen.example");
        result.Value.Account.Role.Should().Be("Manager");
    }

    [Fact]
    public async Task Given_WrongPassword_When_SigningIn_Then_ReturnsInvalidCredentials()
    {
        var result = await Handler.HandleAsync(new SignInCommand("manager@canteen.example", "wrong-password"), CancellationToken.None);

        result.Error.Code.Should().Be("Account.InvalidCredentials");
    }

    [Fact]
    public async Task Given_UnknownEmail_When_SigningIn_Then_ReturnsTheSameInvalidCredentials()
    {
        var result = await Handler.HandleAsync(new SignInCommand("nobody@canteen.example", AccountBuilder.Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.InvalidCredentials");
    }

    [Theory]
    [InlineData(null, AccountBuilder.Password)]
    [InlineData("  ", AccountBuilder.Password)]
    [InlineData("manager@canteen.example", null)]
    [InlineData("manager@canteen.example", "")]
    public async Task Given_AnEmptyField_When_SigningIn_Then_ReturnsInvalidCredentials(string? email, string? password)
    {
        var result = await Handler.HandleAsync(new SignInCommand(email, password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.InvalidCredentials");
    }

    [Fact]
    [Trait("Rule", "R26")]
    public async Task Given_TheRightPassword_When_SigningIn_Then_ReturnsTheAccountsStampForTheCookie()
    {
        var result = await Handler.HandleAsync(new SignInCommand("manager@canteen.example", AccountBuilder.Password), CancellationToken.None);

        result.Value.SecurityStamp.Should().Be(_accounts.Accounts[0].SecurityStamp);
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FiveWrongPasswords_When_SigningInWithTheRightOne_Then_ReturnsTooManySignInsWithTheWait()
    {
        await FailAsync("manager@canteen.example", 5);

        var result = await Handler.HandleAsync(new SignInCommand("manager@canteen.example", AccountBuilder.Password, null, Address), CancellationToken.None);

        result.Error.Code.Should().Be("Account.TooManySignIns");
        result.Error.RetryAfter.Should().Be(TimeSpan.FromMinutes(15));
        result.Error.Message.Should().Contain("15 min");
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FourWrongPasswords_When_SigningInWithTheRightOne_Then_SucceedsAndClearsTheCount()
    {
        await FailAsync("manager@canteen.example", 4);

        var result = await Handler.HandleAsync(new SignInCommand("manager@canteen.example", AccountBuilder.Password, null, Address), CancellationToken.None);
        await FailAsync("manager@canteen.example", 4);

        result.IsSuccess.Should().BeTrue();
        _throttle.LockedFor("manager@canteen.example", Address).Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_ALockedEmail_When_TheWindowHasPassed_Then_TheRightPasswordSignsIn()
    {
        await FailAsync("manager@canteen.example", 5);
        _clock.Advance(TimeSpan.FromMinutes(15));

        var result = await Handler.HandleAsync(new SignInCommand("manager@canteen.example", AccountBuilder.Password, null, Address), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FiveWrongSignInsForAnUnknownEmail_When_SigningInAgain_Then_ItIsLockedLikeAnAccount()
    {
        await FailAsync("nobody@canteen.example", 5);

        var result = await Handler.HandleAsync(new SignInCommand("nobody@canteen.example", "anything", null, Address), CancellationToken.None);

        result.Error.Code.Should().Be("Account.TooManySignIns");
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FiveWrongAdministratorCodes_When_SigningInWithTheRightCode_Then_ReturnsTooManySignIns()
    {
        await WrongAdministratorCodesAsync(5);

        var result = await Handler.HandleAsync(new SignInCommand("admin@canteen.example", AccountBuilder.Password, AdminCode, Address), CancellationToken.None);

        result.Error.Code.Should().Be("Account.TooManySignIns");
    }
}
