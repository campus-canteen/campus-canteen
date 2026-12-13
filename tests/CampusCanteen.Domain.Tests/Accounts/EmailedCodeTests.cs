using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Domain.Tests.Accounts;

/// <summary>
/// <see cref="EmailedCode"/> on its own (teacher's review MIN-01, step F7): the rules of an emailed 6-digit code that
/// <see cref="PendingRegistration"/> (R24) and <see cref="PendingPasswordReset"/> (R25) share, tested directly here
/// (the domain's <c>InternalsVisibleTo</c>), each branch once, besides their tests through the two roots.
/// </summary>
public class EmailedCodeTests
{
    private static readonly DateTime SentAt = new(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc);
    private static readonly VerificationPolicy Policy = new(TimeSpan.FromMinutes(15), TimeSpan.FromSeconds(60), MaxAttempts: 3);

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_LessThanTheWaitSinceTheLastCode_When_AskingToRenew_Then_ReturnsResendTooSoonWithTheWaitLeft()
    {
        var result = EmailedCode.CanRenew(SentAt, SentAt.AddSeconds(45), Policy);

        result.Error.Code.Should().Be("Account.CodeResendTooSoon");
        result.Error.Message.Should().EndWith("in 15 s.");
    }

    [Theory]
    [Trait("Rule", "R24")]
    [InlineData(60)]
    [InlineData(61)]
    public void Given_TheWaitOver_When_AskingToRenew_Then_Succeeds(int seconds)
    {
        var result = EmailedCode.CanRenew(SentAt, SentAt.AddSeconds(seconds), Policy);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_TheRightCodeInTime_When_Verifying_Then_SucceedsAndCountsNothing()
    {
        var failed = 1;

        var result = EmailedCode.Verify(ref failed, SentAt.AddMinutes(15), codeMatches: true, SentAt.AddMinutes(14), Policy);

        result.IsSuccess.Should().BeTrue();
        failed.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_AWrongCodeBelowTheLimit_When_Verifying_Then_ReturnsCodeWrongAndCountsIt()
    {
        var failed = 1;

        var result = EmailedCode.Verify(ref failed, SentAt.AddMinutes(15), codeMatches: false, SentAt, Policy);

        result.Error.Code.Should().Be("Account.CodeWrong");
        failed.Should().Be(2);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_AWrongCodeThatReachesTheLimit_When_Verifying_Then_ReturnsAttemptsExceeded()
    {
        var failed = 2;

        var result = EmailedCode.Verify(ref failed, SentAt.AddMinutes(15), codeMatches: false, SentAt, Policy);

        result.Error.Code.Should().Be("Account.CodeAttemptsExceeded");
        failed.Should().Be(3);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public void Given_TheAttemptsUsedUp_When_VerifyingEvenTheRightCode_Then_ReturnsAttemptsExceededAndCountsNothing()
    {
        var failed = 3;

        var result = EmailedCode.Verify(ref failed, SentAt.AddMinutes(15), codeMatches: true, SentAt, Policy);

        result.Error.Code.Should().Be("Account.CodeAttemptsExceeded");
        failed.Should().Be(3);
    }

    [Theory]
    [Trait("Rule", "R24")]
    [InlineData(15)]
    [InlineData(16)]
    public void Given_TheCodeExpired_When_VerifyingTheRightCode_Then_ReturnsExpired(int minutes)
    {
        var failed = 0;

        var result = EmailedCode.Verify(ref failed, SentAt.AddMinutes(15), codeMatches: true, SentAt.AddMinutes(minutes), Policy);

        result.Error.Code.Should().Be("Account.CodeExpired");
        failed.Should().Be(0);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Given_AnInstantThatIsNotUtc_When_Checking_Then_ItThrows(DateTimeKind kind)
    {
        var instant = DateTime.SpecifyKind(SentAt, kind);

        var check = () => EmailedCode.EnsureUtc(instant);

        check.Should().Throw<ArgumentException>().WithMessage($"Must be a UTC instant (Kind is {kind})*");
    }

    [Fact]
    public void Given_AnInstantThatIsNotUtc_When_AskingToRenew_Then_ItThrows()
    {
        var local = DateTime.SpecifyKind(SentAt.AddMinutes(5), DateTimeKind.Local);

        var renew = () => EmailedCode.CanRenew(SentAt, local, Policy);

        renew.Should().Throw<ArgumentException>();
    }
}
