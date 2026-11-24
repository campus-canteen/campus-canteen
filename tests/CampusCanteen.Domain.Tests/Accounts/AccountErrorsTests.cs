using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Domain.Tests.Accounts;

/// <summary>Error factories that only repositories and handlers return, so no aggregate test reaches them (D13 contract).</summary>
public class AccountErrorsTests
{
    private static readonly Guid Id = Guid.Parse("01a10000-0000-7000-8000-0000000000a1");

    [Fact]
    public void Given_AnId_When_CreatingDuplicateId_Then_IsAConflictNamingTheId()
    {
        var error = AccountErrors.DuplicateId(Id);

        error.Code.Should().Be("Account.DuplicateId");
        error.Type.Should().Be(ErrorType.Conflict);
        error.Message.Should().Contain(Id.ToString());
    }

    [Fact]
    public void Given_AnId_When_CreatingNotFound_Then_IsNotFoundNamingTheId()
    {
        var error = AccountErrors.NotFound(Id);

        error.Code.Should().Be("Account.NotFound");
        error.Type.Should().Be(ErrorType.NotFound);
        error.Message.Should().Contain(Id.ToString());
    }

    [Fact]
    public void Given_AnUnknownEmail_When_CreatingEmailNotFound_Then_HasTheSameCodeAsNotFound()
    {
        var error = AccountErrors.EmailNotFound;

        error.Code.Should().Be("Account.NotFound");
        error.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public void Given_TakenEmail_When_CreatingEmailTaken_Then_IsAConflict()
    {
        AccountErrors.EmailTaken.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public void Given_WrongSignInData_When_CreatingInvalidCredentials_Then_IsUnauthorized()
    {
        var error = AccountErrors.InvalidCredentials;

        error.Code.Should().Be("Account.InvalidCredentials");
        error.Type.Should().Be(ErrorType.Unauthorized);
    }

    [Fact]
    [Trait("Rule", "R17")]
    public void Given_RightPasswordButNoCode_When_CreatingCodeRequired_Then_IsUnauthorized()
    {
        var error = AccountErrors.CodeRequired;

        error.Code.Should().Be("Account.CodeRequired");
        error.Type.Should().Be(ErrorType.Unauthorized);
    }
}
