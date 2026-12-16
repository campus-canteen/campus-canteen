using System.Globalization;

using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Domain.Tests.Orders;

/// <summary>The spending period's refusals (README §7): each a validation error, the limit read from the message by the UI.</summary>
[Trait("Rule", "R38")]
public class SpendingErrorsTests
{
    [Fact]
    public void Given_TheCodes_When_Read_Then_AreValidationErrors()
    {
        var errors = new[] { SpendingErrors.PeriodRequired, SpendingErrors.InvalidPeriod, SpendingErrors.PeriodTooLong };

        var codes = errors.Select(error => error.Code);

        codes.Should().Equal("Spending.PeriodRequired", "Spending.InvalidPeriod", "Spending.PeriodTooLong");
        errors.Should().OnlyContain(error => error.Type == ErrorType.Validation);
    }

    [Fact]
    public void Given_TheLimit_When_Read_Then_IsTheDaysOfALeapYear()
    {
        var leapYear = new DateOnly(2028, 12, 31).DayOfYear;

        var limit = SpendingErrors.MaxPeriodDays;

        limit.Should().Be(leapYear).And.Be(366);
    }

    [Fact]
    public void Given_TheLimit_When_CreatingPeriodTooLong_Then_ItIsTheFirstNumberOfTheMessage()
    {
        var limit = SpendingErrors.MaxPeriodDays.ToString(CultureInfo.InvariantCulture);

        var error = SpendingErrors.PeriodTooLong;

        error.Message.Should().MatchRegex($@"^\D*{limit}(\D|$)");
    }
}
