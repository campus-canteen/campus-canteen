using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Domain.Tests.Accounts;

public class PendingRegistrationTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc);
    private static readonly VerificationPolicy Policy = VerificationPolicy.Default;

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_ADetailsAndAHashedCode_When_Starting_Then_KeepsThemNormalisedWithTheCodesTimes()
    {
        var registration = PendingRegistration.Start(new NewRegistration(" Ana@Info.UAIC.ro ", " Ana Pop ", "hashed:pw", "hashed:123456"), Now, Policy);

        registration.Id.Should().NotBe(Guid.Empty);
        registration.Email.Should().Be("ana@info.uaic.ro");
        registration.Name.Should().Be("Ana Pop");
        registration.PasswordHash.Should().Be("hashed:pw");
        registration.CodeHash.Should().Be("hashed:123456");
        registration.SentAtUtc.Should().Be(Now);
        registration.ExpiresAtUtc.Should().Be(Now.AddMinutes(15));
        registration.FailedAttempts.Should().Be(0);
        registration.ResendAtUtc(Policy).Should().Be(Now.AddSeconds(60));
    }

    [Fact]
    public void Given_ALocalInstant_When_Starting_Then_Throws()
    {
        var local = DateTime.SpecifyKind(Now, DateTimeKind.Local);

        var start = () => PendingRegistration.Start(new NewRegistration("ana@info.uaic.ro", "Ana", "h", "c"), local, Policy);

        start.Should().Throw<ArgumentException>();
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_TheWaitNotOver_When_AskingForANewCode_Then_ReturnsResendTooSoonAndChangesNothing()
    {
        var registration = Started();

        var result = registration.Renew("Ana Two", "hashed:new", "hashed:654321", Now.AddSeconds(59), Policy);

        result.Error.Code.Should().Be("Account.CodeResendTooSoon");
        result.Error.Type.Should().Be(ErrorType.TooManyRequests);
        result.Error.Message.Should().Contain("1 s");
        registration.Name.Should().Be("Ana");
        registration.CodeHash.Should().Be("hashed:123456");
        registration.SentAtUtc.Should().Be(Now);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_TheWaitOver_When_AskingForANewCode_Then_ReplacesTheDetailsAndTheCodeAndStartsTheAttemptsAgain()
    {
        var registration = Started();
        registration.Verify(false, Now.AddSeconds(5), Policy);
        var later = Now.AddSeconds(60);

        var result = registration.Renew(" Ana Two ", "hashed:new", "hashed:654321", later, Policy);

        result.IsSuccess.Should().BeTrue();
        registration.Name.Should().Be("Ana Two");
        registration.PasswordHash.Should().Be("hashed:new");
        registration.CodeHash.Should().Be("hashed:654321");
        registration.SentAtUtc.Should().Be(later);
        registration.ExpiresAtUtc.Should().Be(later.AddMinutes(15));
        registration.FailedAttempts.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_TheRightCodeInTime_When_Verifying_Then_Succeeds()
    {
        var registration = Started();

        var result = registration.Verify(true, Now.AddMinutes(14), Policy);

        result.IsSuccess.Should().BeTrue();
        registration.FailedAttempts.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_AWrongCode_When_Verifying_Then_ReturnsCodeWrongAndCountsTheAttempt()
    {
        var registration = Started();

        var result = registration.Verify(false, Now.AddMinutes(1), Policy);

        result.Error.Code.Should().Be("Account.CodeWrong");
        registration.FailedAttempts.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_FourWrongCodes_When_TheFifthIsWrong_Then_ReturnsAttemptsExceeded()
    {
        var registration = WithWrongAttempts(4);

        var result = registration.Verify(false, Now.AddMinutes(1), Policy);

        result.Error.Code.Should().Be("Account.CodeAttemptsExceeded");
        registration.FailedAttempts.Should().Be(5);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_FiveWrongCodes_When_TheRightOneComes_Then_ReturnsAttemptsExceededWithoutCounting()
    {
        var registration = WithWrongAttempts(5);

        var result = registration.Verify(true, Now.AddMinutes(1), Policy);

        result.Error.Code.Should().Be("Account.CodeAttemptsExceeded");
        registration.FailedAttempts.Should().Be(5);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Rule", "R24")]
    public void Given_TheCodesLifetimeOver_When_Verifying_Then_ReturnsCodeExpiredWithoutCounting(bool codeMatches)
    {
        var registration = Started();

        var result = registration.Verify(codeMatches, Now.AddMinutes(15), Policy);

        result.Error.Code.Should().Be("Account.CodeExpired");
        registration.FailedAttempts.Should().Be(0);
    }

    [Fact]
    public void Given_ALocalInstant_When_Verifying_Then_Throws()
    {
        var registration = Started();

        var verify = () => registration.Verify(true, DateTime.SpecifyKind(Now, DateTimeKind.Unspecified), Policy);

        verify.Should().Throw<ArgumentException>();
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_AStartedSignUp_When_MakingTheAccount_Then_IsAStudentWithItsEmailNameAndHash()
    {
        var registration = Started();

        var account = registration.ToAccount().Value;

        account.Email.Should().Be("ana@info.uaic.ro");
        account.Name.Should().Be("Ana");
        account.PasswordHash.Should().Be("hashed:pw");
        account.Role.Should().Be(AccountRole.Student);
        account.TotpSecret.Should().BeNull();
    }

    private static PendingRegistration Started() =>
        PendingRegistration.Start(new NewRegistration("ana@info.uaic.ro", "Ana", "hashed:pw", "hashed:123456"), Now, Policy);

    private static PendingRegistration WithWrongAttempts(int attempts)
    {
        var registration = Started();
        _ = Enumerable.Range(0, attempts).Select(_ => registration.Verify(false, Now.AddMinutes(1), Policy)).ToList();
        return registration;
    }
}
