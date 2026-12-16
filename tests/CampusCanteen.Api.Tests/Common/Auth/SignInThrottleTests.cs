using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Common.Auth;

/// <summary>R30 (D62): the sliding window per email and per client address, on a clock the tests move.</summary>
public class SignInThrottleTests
{
    private const string Email = "ana@info.uaic.ro";
    private const string Address = "10.0.0.7";

    private readonly TestClock _clock = TestClock.MondayMorning();

    private SignInThrottle Throttle(int perEmail = 5, int perAddress = 50, int minutes = 15) => new(
        _clock,
        Options.Create(new CanteenOptions
        {
            SignInFailuresPerEmail = perEmail,
            SignInFailuresPerAddress = perAddress,
            SignInLockMinutes = minutes,
        }));

    private static void FailEmailOnly(SignInThrottle throttle, int times, string? email = Email)
    {
        for (var i = 0; i < times; i++)
        {
            throttle.Failed(email);
        }
    }

    private static void Fail(SignInThrottle throttle, int times, string? email = Email, string? address = Address)
    {
        for (var i = 0; i < times; i++)
        {
            throttle.Failed(email, address);
        }
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_FourWrongSignIns_When_Asking_Then_TheEmailIsNotLocked()
    {
        var throttle = Throttle();
        Fail(throttle, 4);

        throttle.LockedFor(Email, Address).Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_FiveWrongSignInsAtOnce_When_Asking_Then_TheEmailIsLockedForTheWholeWindow()
    {
        var throttle = Throttle();
        Fail(throttle, 5);

        throttle.LockedFor(Email, "10.0.0.8").Should().Be(TimeSpan.FromMinutes(15));
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_TheEmailInAnotherSpelling_When_Asking_Then_ItIsTheSameCount()
    {
        var throttle = Throttle();
        Fail(throttle, 5, " ANA@Info.uaic.ro ");

        throttle.LockedFor(Email, Address).Should().NotBeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_ALockedEmail_When_TheOldestFailureIsAWindowOld_Then_TheLockEnds()
    {
        var throttle = Throttle();
        throttle.Failed(Email, Address);
        _clock.Advance(TimeSpan.FromMinutes(5));
        Fail(throttle, 4);

        throttle.LockedFor(Email, Address).Should().Be(TimeSpan.FromMinutes(10));

        _clock.Advance(TimeSpan.FromMinutes(10));
        throttle.LockedFor(Email, Address).Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_MoreFailuresThanTheLimit_When_Asking_Then_TheLockLastsUntilTheCountFallsBelowIt()
    {
        var throttle = Throttle();
        throttle.Failed(Email, Address);
        _clock.Advance(TimeSpan.FromMinutes(5));
        Fail(throttle, 5);

        throttle.LockedFor(Email, Address).Should().Be(TimeSpan.FromMinutes(15));
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_ALockedEmail_When_Cleared_Then_ItIsOpenAgain()
    {
        var throttle = Throttle(perAddress: 100);
        Fail(throttle, 5);

        throttle.Clear(" Ana@info.uaic.ro");

        throttle.LockedFor(Email, Address).Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_ALockedAddress_When_ClearingAnEmail_Then_TheAddressStaysLocked()
    {
        var throttle = Throttle(perAddress: 5);
        Fail(throttle, 5);

        throttle.Clear(Email);

        throttle.LockedFor(Email, Address).Should().NotBeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_ManyEmailsFromOneAddress_When_ItReachesItsLimit_Then_EveryEmailFromItIsLockedButNotFromElsewhere()
    {
        var throttle = Throttle(perAddress: 3);
        throttle.Failed("a@info.uaic.ro", Address);
        throttle.Failed("b@info.uaic.ro", Address);
        throttle.Failed("c@info.uaic.ro", Address);

        throttle.LockedFor("d@info.uaic.ro", Address).Should().Be(TimeSpan.FromMinutes(15));
        throttle.LockedFor("d@info.uaic.ro", "10.0.0.8").Should().BeNull();
    }

    [Theory]
    [Trait("Rule", "R30")]
    [InlineData(null)]
    [InlineData("  ")]
    public void Given_ABlankEmail_When_Failing_Then_OnlyTheAddressCounts(string? blank)
    {
        var throttle = Throttle(perEmail: 1, perAddress: 2);

        throttle.Failed(blank, Address);

        throttle.LockedFor(blank, "10.0.0.8").Should().BeNull();
        throttle.LockedFor(blank, Address).Should().BeNull();
        throttle.Failed(blank, Address);
        throttle.LockedFor(blank, Address).Should().NotBeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_NoKnownAddress_When_Failing_Then_EveryUnknownAddressSharesOneCount()
    {
        var throttle = Throttle(perAddress: 2);
        throttle.Failed("a@info.uaic.ro", null);
        throttle.Failed("b@info.uaic.ro", null);

        throttle.LockedFor("c@info.uaic.ro", null).Should().NotBeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_FailuresOlderThanTheWindow_When_TheNextFailureSweeps_Then_TheyNoLongerCount()
    {
        var throttle = Throttle(perEmail: 2);
        throttle.Failed(Email, Address);
        _clock.Advance(TimeSpan.FromMinutes(16));
        throttle.Failed("other@info.uaic.ro", Address);
        _clock.Advance(TimeSpan.FromMinutes(16));

        throttle.Failed(Email, Address);

        throttle.LockedFor(Email, Address).Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_FiveWrongPasswordsOfTheEmailAlone_When_Asking_Then_TheEmailIsLockedWhateverTheAddress()
    {
        var throttle = Throttle();
        FailEmailOnly(throttle, 5);

        throttle.LockedFor(Email).Should().Be(TimeSpan.FromMinutes(15));
        throttle.LockedFor(Email, Address).Should().Be(TimeSpan.FromMinutes(15));
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_WrongPasswordsOfTheEmailAlone_When_AskingForTheAddress_Then_NoAddressIsCounted()
    {
        var throttle = Throttle(perAddress: 1);
        FailEmailOnly(throttle, 1);

        throttle.LockedFor("other@info.uaic.ro", Address).Should().BeNull();
        throttle.LockedFor("other@info.uaic.ro").Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public void Given_ABlankEmail_When_CountingOrAskingByTheEmailAlone_Then_NothingIsCountedOrLocked()
    {
        var throttle = Throttle(perEmail: 1);
        FailEmailOnly(throttle, 3, email: "  ");

        throttle.LockedFor("  ").Should().BeNull();
        throttle.LockedFor(null).Should().BeNull();
    }
}
