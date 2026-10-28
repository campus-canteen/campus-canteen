using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Domain.Tests.MenuItems;

public class PriceTests
{
    [Theory]
    [Trait("Rule", "R12")]
    [InlineData("12.5", "12.5")]
    [InlineData("0.01", "0.01")]
    [InlineData("2.345", "2.35")]
    [InlineData("2.344", "2.34")]
    public void Given_PositiveAmount_When_Creating_Then_RoundsToTwoDecimalsAwayFromZero(string amount, string expected)
    {
        var input = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        var price = Price.Create(input);

        price.Value.Amount.Should().Be(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [Trait("Rule", "R12")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("0.004")]
    public void Given_AmountNotAboveZeroAfterRounding_When_Creating_Then_ReturnsInvalidPrice(string amount)
    {
        var input = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        var price = Price.Create(input);

        price.Error.Code.Should().Be("MenuItem.InvalidPrice");
    }
}
