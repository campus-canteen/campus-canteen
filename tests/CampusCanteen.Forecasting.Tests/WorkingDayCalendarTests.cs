namespace CampusCanteen.Forecasting.Tests;

public sealed class WorkingDayCalendarTests
{
    private static readonly DateOnly Friday = new(2026, 11, 27);
    private static readonly DateOnly Monday = new(2026, 11, 30);
    private static readonly WorkingDayCalendar Calendar = new([new DateOnly(2026, 12, 1)]);

    [Theory]
    [InlineData(2026, 11, 27, true)]
    [InlineData(2026, 11, 28, false)]
    [InlineData(2026, 11, 29, false)]
    [InlineData(2026, 12, 1, false)]
    public void Given_ADate_When_Checking_Then_OnlyWeekdaysThatAreNotHolidaysAreWorkingDays(int year, int month, int day, bool expected)
    {
        var date = new DateOnly(year, month, day);

        var working = Calendar.IsWorkingDay(date);

        working.Should().Be(expected);
    }

    [Fact]
    public void Given_AFriday_When_AskingTheNextWorkingDay_Then_ItSkipsTheWeekend()
    {
        var next = Calendar.Next(Friday);

        next.Should().Be(Monday);
    }

    [Fact]
    public void Given_TheDayBeforeAHoliday_When_AskingTheNextWorkingDay_Then_ItSkipsTheHoliday()
    {
        var next = Calendar.Next(Monday);

        next.Should().Be(new DateOnly(2026, 12, 2));
    }

    [Fact]
    public void Given_AMonday_When_AskingThePreviousWorkingDay_Then_ItIsTheFriday()
    {
        var previous = Calendar.Previous(Monday);

        previous.Should().Be(Friday);
    }

    [Fact]
    public void Given_ARangeOverAWeekendAndAHoliday_When_ListingIt_Then_OnlyItsWorkingDaysBothEndsIncluded()
    {
        var days = Calendar.Between(Friday, new DateOnly(2026, 12, 2));

        days.Should().Equal(Friday, Monday, new DateOnly(2026, 12, 2));
    }

    [Fact]
    public void Given_AnEmptyRange_When_ListingIt_Then_ThereAreNoDays()
    {
        var days = Calendar.Between(Monday, Friday);

        days.Should().BeEmpty();
    }
}
