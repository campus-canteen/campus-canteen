using CampusCanteen.Api.Features.Reports.Shared;

namespace CampusCanteen.Api.Tests.Features.Reports.Shared;

public sealed class WasteTests
{
    [Theory]
    [InlineData(10, 4, 6)]
    [InlineData(10, 10, 0)]
    [InlineData(10, 12, 0)]
    public void Given_CookedAndOrdered_When_CountingTheLeftover_Then_ItIsWhatNoOrderTookNeverBelowZero(int cooked, int ordered, int leftover)
    {
        var result = Waste.Leftover(cooked, ordered);

        result.Should().Be(leftover);
    }

    [Theory]
    [InlineData(2, 3, 0.6667)]
    [InlineData(5, 5, 1d)]
    [InlineData(0, 8, 0d)]
    public void Given_WastedAndCooked_When_Rating_Then_ItIsTheirShareToFourDecimals(int wasted, int cooked, double rate)
    {
        var result = Waste.Rate(wasted, cooked);

        result.Should().Be(rate);
    }

    [Fact]
    public void Given_NothingCooked_When_Rating_Then_TheRateIsZero()
    {
        var result = Waste.Rate(0, 0);

        result.Should().Be(0d);
    }
}
