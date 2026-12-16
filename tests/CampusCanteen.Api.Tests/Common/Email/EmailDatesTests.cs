using CampusCanteen.Api.Common.Email;

namespace CampusCanteen.Api.Tests.Common.Email;

/// <summary>D63, D70: a day, a time and an amount as every email writes them, the same on every machine.</summary>
public sealed class EmailDatesTests
{
    [Theory]
    [InlineData(null, "Monday 2 November 2026")]
    [InlineData("de", "Monday 2 November 2026")]
    [InlineData("ro", "luni, 2 noiembrie 2026")]
    [InlineData("FR", "lundi 2 novembre 2026")]
    public void Given_ALanguage_When_WritingADay_Then_UsesItsNames(string? language, string expected)
    {
        var text = EmailDates.Day(language, new DateOnly(2026, 11, 2));

        text.Should().Be(expected);
    }

    [Theory]
    [InlineData(null, "1234.50 RON")]
    [InlineData("ro", "1234,50 RON")]
    [InlineData("fr", "1234,50 RON")]
    public void Given_ALanguage_When_WritingAnAmount_Then_UsesItsDecimalSeparator(string? language, string expected)
    {
        var text = EmailDates.Money(language, 1234.5m);

        text.Should().Be(expected);
    }

    [Fact]
    public void Given_ATime_When_Writing_Then_IsHoursAndMinutes()
    {
        var text = EmailDates.Time(new TimeOnly(9, 5));

        text.Should().Be("09:05");
    }
}
