using CampusCanteen.Api.Common.Auth;

namespace CampusCanteen.Api.Tests.Common.Auth;

/// <summary>R17's codes against the SHA-1 test vectors of RFC 6238, Appendix B (the last 6 of their 8 digits).</summary>
public class TotpCodesTests
{
    private const string Secret = AccountBuilder.TotpSecret;

    [Theory]
    [Trait("Rule", "R17")]
    [InlineData(59L, "287082")]
    [InlineData(1111111109L, "081804")]
    [InlineData(1111111111L, "050471")]
    [InlineData(1234567890L, "005924")]
    [InlineData(2000000000L, "279037")]
    [InlineData(20000000000L, "353130")]
    public void Given_TheRfcTestTime_When_GettingTheCurrentCode_Then_IsTheRfcCode(long unixSeconds, string expected)
    {
        var totp = new TotpCodes(TestClock.AtUtc(DateTimeOffset.FromUnixTimeSeconds(unixSeconds)));

        var code = totp.Current(Secret);

        code.Should().Be(expected);
    }

    [Theory]
    [Trait("Rule", "R17")]
    [InlineData("287082")]
    [InlineData(" 287 082 ")]
    public void Given_TheCodeOfNow_When_Verifying_Then_IsAccepted(string code)
    {
        var totp = new TotpCodes(TestClock.AtUtc(DateTimeOffset.FromUnixTimeSeconds(59)));

        var valid = totp.Verify(Secret, code);

        valid.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R17")]
    public void Given_ACodeOneStepOld_When_Verifying_Then_IsStillAccepted()
    {
        var clock = TestClock.AtUtc(DateTimeOffset.FromUnixTimeSeconds(59));
        var totp = new TotpCodes(clock);
        var code = totp.Current(Secret);
        clock.Advance(TotpCodes.Step);

        var valid = totp.Verify(Secret, code);

        valid.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R17")]
    public void Given_ACodeTwoStepsOld_When_Verifying_Then_IsRefused()
    {
        var clock = TestClock.AtUtc(DateTimeOffset.FromUnixTimeSeconds(59));
        var totp = new TotpCodes(clock);
        var code = totp.Current(Secret);
        clock.Advance(TotpCodes.Step * 2);

        var valid = totp.Verify(Secret, code);

        valid.Should().BeFalse();
    }

    [Theory]
    [Trait("Rule", "R17")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("287083")]
    [InlineData("28708")]
    [InlineData("2870822")]
    [InlineData("28708a")]
    public void Given_AMissingOrWrongCode_When_Verifying_Then_IsRefused(string? code)
    {
        var totp = new TotpCodes(TestClock.AtUtc(DateTimeOffset.FromUnixTimeSeconds(59)));

        var valid = totp.Verify(Secret, code);

        valid.Should().BeFalse();
    }

    [Theory]
    [Trait("Rule", "R17")]
    [InlineData(null)]
    [InlineData("")]
    public void Given_NoSecret_When_Verifying_Then_NoCodeMatches(string? secret)
    {
        var totp = new TotpCodes(TestClock.MondayMorning());

        var valid = totp.Verify(secret, "123456");

        valid.Should().BeFalse();
    }

    [Fact]
    public void Given_NoSecret_When_GettingTheCurrentCode_Then_Throws()
    {
        var totp = new TotpCodes(TestClock.MondayMorning());

        var current = () => totp.Current(null!);

        current.Should().Throw<ArgumentNullException>();
    }
}
