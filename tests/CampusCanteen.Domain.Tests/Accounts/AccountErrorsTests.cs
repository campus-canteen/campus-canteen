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

    [Fact]
    [Trait("Rule", "R23")]
    public void Given_TwoDomains_When_CreatingEmailDomainNotAllowed_Then_IsAValidationErrorNamingBoth()
    {
        var error = AccountErrors.EmailDomainNotAllowed(["info.uaic.ro", "uaic.ro"]);

        error.Code.Should().Be("Account.EmailDomainNotAllowed");
        error.Type.Should().Be(ErrorType.Validation);
        error.Message.Should().Contain("@info.uaic.ro or @uaic.ro");
    }

    [Theory]
    [InlineData(0.2, "1 s")]
    [InlineData(30.4, "31 s")]
    [Trait("Rule", "R24")]
    public void Given_AWait_When_CreatingCodeResendTooSoon_Then_NamesTheWholeSecondsLeft(double seconds, string expected)
    {
        var error = AccountErrors.CodeResendTooSoon(TimeSpan.FromSeconds(seconds));

        error.Code.Should().Be("Account.CodeResendTooSoon");
        error.Type.Should().Be(ErrorType.TooManyRequests);
        error.Message.Should().Contain(expected);
    }

    [Theory]
    [InlineData(5, "1 min")]
    [InlineData(14 * 60 + 1, "15 min")]
    [Trait("Rule", "R30")]
    public void Given_AWait_When_CreatingTooManySignIns_Then_NamesTheWholeMinutesLeftAndCarriesTheWait(double seconds, string expected)
    {
        var error = AccountErrors.TooManySignIns(TimeSpan.FromSeconds(seconds));

        error.Code.Should().Be("Account.TooManySignIns");
        error.Type.Should().Be(ErrorType.TooManyRequests);
        error.Message.Should().Contain(expected);
        error.RetryAfter.Should().Be(TimeSpan.FromSeconds(seconds));
    }

    [Fact]
    public void Given_AnyOtherError_When_Created_Then_HasNoRetryAfter()
    {
        AccountErrors.CodeResendTooSoon(TimeSpan.FromSeconds(30)).RetryAfter.Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_NoSignUpWaiting_When_CreatingRegistrationNotFound_Then_IsNotFound()
    {
        var error = AccountErrors.RegistrationNotFound;

        error.Code.Should().Be("Account.RegistrationNotFound");
        error.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_TheCodeRefusals_When_Read_Then_AreBusinessRules()
    {
        Error[] errors = [AccountErrors.CodeExpired, AccountErrors.CodeWrong, AccountErrors.CodeAttemptsExceeded];

        errors.Select(e => e.Type).Should().AllBeEquivalentTo(ErrorType.BusinessRule);
        errors.Select(e => e.Code).Should().Equal("Account.CodeExpired", "Account.CodeWrong", "Account.CodeAttemptsExceeded");
    }

    [Fact]
    public void Given_AMailServerThatRefuses_When_CreatingSendFailed_Then_IsUnavailable()
    {
        var error = EmailErrors.SendFailed;

        error.Code.Should().Be("Email.SendFailed");
        error.Type.Should().Be(ErrorType.Unavailable);
    }

    [Fact]
    [Trait("Rule", "R26")]
    public void Given_AWrongCurrentPassword_When_CreatingCurrentPasswordWrong_Then_IsABusinessRule()
    {
        var error = AccountErrors.CurrentPasswordWrong;

        error.Code.Should().Be("Account.CurrentPasswordWrong");
        error.Type.Should().Be(ErrorType.BusinessRule);
    }
}
