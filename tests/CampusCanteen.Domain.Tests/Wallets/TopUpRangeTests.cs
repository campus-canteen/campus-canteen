using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Domain.Tests.Wallets;

[Trait("Decision", "D66")]
public class TopUpRangeTests
{
    [Theory]
    [InlineData("1")]
    [InlineData("500")]
    [InlineData("12.34")]
    [InlineData("50.10")]
    public void Given_AnAmountInTheCountersRange_When_Checking_Then_Succeeds(string amount)
    {
        var result = TopUpRange.Counter.Check(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture));

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData("0.99")]
    [InlineData("500.01")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10.005")]
    public void Given_AnAmountOutsideTheCountersRange_When_Checking_Then_ReturnsInvalidTopUp(string amount)
    {
        var result = TopUpRange.Counter.Check(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture));

        result.Error.Code.Should().Be("Wallet.InvalidTopUp");
        result.Error.Message.Should().Contain("1.00 to 500.00 RON");
    }

    [Theory]
    [Trait("Decision", "D67")]
    [InlineData("10", true)]
    [InlineData("500", true)]
    [InlineData("9.99", false)]
    [InlineData("500.01", false)]
    public void Given_AnAmountByCard_When_Checking_Then_OnlyTenToFiveHundredPasses(string amount, bool allowed)
    {
        var result = TopUpRange.Card.Check(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture));

        result.IsSuccess.Should().Be(allowed);
    }

    [Fact]
    public void Given_NoAmount_When_Checking_Then_ReturnsInvalidTopUp()
    {
        TopUpRange.Counter.Check(null).Error.Code.Should().Be("Wallet.InvalidTopUp");
    }
}
