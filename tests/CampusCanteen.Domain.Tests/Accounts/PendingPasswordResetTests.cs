using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Domain.Tests.Accounts;

public class PendingPasswordResetTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly VerificationPolicy Policy = VerificationPolicy.Default;
    private static readonly Guid AccountId = Guid.CreateVersion7();

    [Fact]
    [Trait("Rule", "R25")]
    public void Given_AnAccountAndAHashedCode_When_Starting_Then_KeepsThemWithTheCodesTimes()
    {
        var reset = PendingPasswordReset.Start(AccountId, "hashed:123456", Now, Policy);

        reset.Id.Should().NotBe(Guid.Empty);
        reset.AccountId.Should().Be(AccountId);
        reset.CodeHash.Should().Be("hashed:123456");
        reset.SentAtUtc.Should().Be(Now);
        reset.ExpiresAtUtc.Should().Be(Now.AddMinutes(15));
        reset.FailedAttempts.Should().Be(0);
    }

    [Fact]
    public void Given_ALocalInstant_When_Starting_Then_Throws()
    {
        var local = DateTime.SpecifyKind(Now, DateTimeKind.Local);

        var start = () => PendingPasswordReset.Start(AccountId, "hashed:123456", local, Policy);

        start.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_NoAccount_When_Starting_Then_Throws()
    {
        var start = () => PendingPasswordReset.Start(Guid.Empty, "hashed:123456", Now, Policy);

        start.Should().Throw<ArgumentException>();
    }

    [Fact]
    [Trait("Rule", "R25")]
    public void Given_TheWaitNotOver_When_AskingForANewCode_Then_ReturnsResendTooSoonAndChangesNothing()
    {
        var reset = PendingPasswordReset.Start(AccountId, "hashed:123456", Now, Policy);

        var result = reset.Renew("hashed:654321", Now.AddSeconds(59), Policy);

        result.Error.Code.Should().Be("Account.CodeResendTooSoon");
        reset.CodeHash.Should().Be("hashed:123456");
        reset.SentAtUtc.Should().Be(Now);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public void Given_TheWaitOverAndWrongAttempts_When_AskingForANewCode_Then_ReplacesTheCodeAndStartsTheAttemptsAgain()
    {
        var reset = PendingPasswordReset.Start(AccountId, "hashed:123456", Now, Policy);
        reset.Verify(codeMatches: false, Now.AddSeconds(10), Policy);
        var later = Now.AddSeconds(60);

        var result = reset.Renew("hashed:654321", later, Policy);

        result.IsSuccess.Should().BeTrue();
        reset.CodeHash.Should().Be("hashed:654321");
        reset.SentAtUtc.Should().Be(later);
        reset.ExpiresAtUtc.Should().Be(later.AddMinutes(15));
        reset.FailedAttempts.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public void Given_TheRightCodeInTime_When_Verifying_Then_Succeeds()
    {
        var reset = PendingPasswordReset.Start(AccountId, "hashed:123456", Now, Policy);

        var result = reset.Verify(codeMatches: true, Now.AddMinutes(14), Policy);

        result.IsSuccess.Should().BeTrue();
        reset.FailedAttempts.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public void Given_AWrongCode_When_Verifying_Then_ReturnsCodeWrongAndCountsTheAttempt()
    {
        var reset = PendingPasswordReset.Start(AccountId, "hashed:123456", Now, Policy);

        var result = reset.Verify(codeMatches: false, Now.AddMinutes(1), Policy);

        result.Error.Code.Should().Be("Account.CodeWrong");
        reset.FailedAttempts.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public void Given_FourWrongCodes_When_TheFifthIsWrong_Then_ReturnsAttemptsExceeded()
    {
        var reset = PendingPasswordReset.Start(AccountId, "hashed:123456", Now, Policy);
        reset.Verify(false, Now, Policy);
        reset.Verify(false, Now, Policy);
        reset.Verify(false, Now, Policy);
        reset.Verify(false, Now, Policy);

        var result = reset.Verify(false, Now, Policy);

        result.Error.Code.Should().Be("Account.CodeAttemptsExceeded");
        reset.FailedAttempts.Should().Be(5);
    }

    [Theory]
    [Trait("Rule", "R25")]
    [InlineData(true)]
    [InlineData(false)]
    public void Given_TheCodesLifetimeOver_When_Verifying_Then_ReturnsCodeExpiredWithoutCounting(bool codeMatches)
    {
        var reset = PendingPasswordReset.Start(AccountId, "hashed:123456", Now, Policy);

        var result = reset.Verify(codeMatches, Now.AddMinutes(15), Policy);

        result.Error.Code.Should().Be("Account.CodeExpired");
        reset.FailedAttempts.Should().Be(0);
    }
}
