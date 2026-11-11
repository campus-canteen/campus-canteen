using CampusCanteen.Api.Common;

namespace CampusCanteen.Api.Tests.Common;

/// <summary>The pickup-hours check the API runs at startup (Program.cs, ValidateOnStart), so a bad config never serves.</summary>
public sealed class CanteenOptionsTests
{
    [Fact]
    [Trait("Rule", "R3")]
    public void Given_TheDefaults_When_CheckingThePickupHours_Then_TheyHoldWholeWindows()
    {
        var options = new CanteenOptions();

        var valid = options.HasWholePickupWindows();

        valid.Should().BeTrue();
    }

    [Theory]
    [Trait("Rule", "R3")]
    [InlineData(15, 0, 12, 0, 15)]
    [InlineData(12, 0, 12, 0, 15)]
    [InlineData(12, 0, 15, 0, 25)]
    [InlineData(12, 0, 15, 0, 0)]
    public void Given_HoursBackwardsEmptyOrNotAWholeNumberOfWindows_When_Checking_Then_TheyAreRefused(
        int startHour, int startMinute, int endHour, int endMinute, int windowMinutes)
    {
        var options = new CanteenOptions
        {
            PickupStartLocal = new TimeOnly(startHour, startMinute),
            PickupEndLocal = new TimeOnly(endHour, endMinute),
            PickupWindowMinutes = windowMinutes,
        };

        var valid = options.HasWholePickupWindows();

        valid.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R3")]
    public void Given_HalfHourWindowsFrom1130To1400_When_Checking_Then_TheyHoldWholeWindows()
    {
        var options = new CanteenOptions
        {
            PickupStartLocal = new TimeOnly(11, 30),
            PickupEndLocal = new TimeOnly(14, 0),
            PickupWindowMinutes = 30,
        };

        var valid = options.HasWholePickupWindows();

        valid.Should().BeTrue();
    }
}
