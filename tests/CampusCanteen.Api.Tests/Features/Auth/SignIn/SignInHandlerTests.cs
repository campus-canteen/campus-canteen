using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Auth.SignIn;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Auth.SignIn;

public class SignInHandlerTests
{
    /// <summary>The RFC 6238 test key's code at its first test time, Unix second 59.</summary>
    private const string AdminCode = "287082";

    private readonly FakeAccountRepository _accounts = new(
        AccountBuilder.With("manager@canteen.example", AccountRole.Manager),
        AccountBuilder.With("admin@canteen.example", AccountRole.Administrator),
        AccountBuilder.Deactivated("former@canteen.example", AccountRole.CounterStaff));

    private SignInHandler Handler =>
        new(_accounts, new FakePasswordHasher(), new TotpCodes(TestClock.AtUtc(DateTimeOffset.FromUnixTimeSeconds(59))));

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
}
