using CampusCanteen.Api.Features.Auth.SignIn;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Auth.SignIn;

public class SignInHandlerTests
{
    private readonly FakeAccountRepository _accounts = new(AccountBuilder.With("manager@canteen.example", AccountRole.Manager));

    private SignInHandler Handler => new(_accounts, new FakePasswordHasher());

    [Fact]
    public async Task Given_RightEmailInOtherCaseAndRightPassword_When_SigningIn_Then_ReturnsTheAccountWithItsRole()
    {
        var result = await Handler.HandleAsync(new SignInCommand(" MANAGER@canteen.example ", AccountBuilder.Password), CancellationToken.None);

        result.Value.Id.Should().Be(_accounts.Accounts[0].Id);
        result.Value.Email.Should().Be("manager@canteen.example");
        result.Value.Role.Should().Be("Manager");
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
}
