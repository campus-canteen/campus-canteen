namespace CampusCanteen.Forecasting.Tests;

public sealed class DishSharesTests
{
    private static readonly Guid Soup = Guid.CreateVersion7();
    private static readonly Guid Stew = Guid.CreateVersion7();
    private static readonly Guid Salad = Guid.CreateVersion7();
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = new(2026, 11, 3);

    [Fact]
    public void Given_TwoMenus_When_Weighing_Then_EachDishIsItsMeanShareTimesTheMenuSize()
    {
        // Monday: soup 60 of 100 on a menu of 2 → 1.2, stew 0.8. Tuesday: soup 30 of 90 on a menu of 3 → 1.0, stew 1.0, salad 1.0.
        var shares = DishShares.From(
        [
            new(Monday, Soup, 60), new(Monday, Stew, 40),
            new(Tuesday, Soup, 30), new(Tuesday, Stew, 30), new(Tuesday, Salad, 30),
        ]);

        shares.WeightOf(Soup).Weight.Should().BeApproximately(1.1, 1e-9);
        shares.WeightOf(Stew).Weight.Should().BeApproximately(0.9, 1e-9);
        shares.WeightOf(Salad).Weight.Should().BeApproximately(1.0, 1e-9);
        (shares.WeightOf(Soup).DaysServed, shares.WeightOf(Stew).DaysServed, shares.WeightOf(Salad).DaysServed).Should().Be((2, 2, 1));
    }

    [Fact]
    public void Given_ADishNobodyOrderedOnAMenuWithOrders_When_Weighing_Then_ItWeighsZero()
    {
        var shares = DishShares.From([new(Monday, Soup, 50), new(Monday, Stew, 0)]);

        shares.WeightOf(Stew).Should().Be(new DishWeight(0, 1));
    }

    [Fact]
    [Trait("Rule", "R19")]
    public void Given_ASoldOutDishThatTurnedPortionsAway_When_Weighing_Then_ItsShareCountsThemAsDemand()
    {
        // Soup sold out at 40 and turned 20 away: demand 60 of 100 on a menu of 2 → 1.2, stew 0.8 (40 / 100 × 2).
        var shares = DishShares.From([new(Monday, Soup, 40, TurnedAway: 20), new(Monday, Stew, 40)]);

        shares.WeightOf(Soup).Weight.Should().BeApproximately(1.2, 1e-9);
        shares.WeightOf(Stew).Weight.Should().BeApproximately(0.8, 1e-9);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public void Given_AMenuWhoseOnlyDemandWasTurnedAway_When_Weighing_Then_ItIsNotSkipped()
    {
        var shares = DishShares.From([new(Monday, Soup, 0, TurnedAway: 5), new(Monday, Stew, 0)]);

        shares.WeightOf(Soup).Should().Be(new DishWeight(2, 1));
    }

    [Fact]
    public void Given_AMenuNobodyOrderedFrom_When_Weighing_Then_ItIsSkipped()
    {
        var shares = DishShares.From([new(Monday, Soup, 0), new(Monday, Stew, 0), new(Tuesday, Soup, 10), new(Tuesday, Stew, 30)]);

        shares.WeightOf(Soup).Should().Be(new DishWeight(0.5, 1));
    }

    [Fact]
    public void Given_ADishNeverServed_When_Weighing_Then_ItIsAnAverageDishWithNoDays()
    {
        var shares = DishShares.From([]);

        shares.WeightOf(Soup).Should().Be(new DishWeight(DishShares.DefaultWeight, 0));
    }

    [Fact]
    public void Given_WeightedDishes_When_Splitting_Then_ThePartsFollowTheWeightsInTheGivenOrder()
    {
        var shares = DishShares.From([new(Monday, Soup, 75), new(Monday, Stew, 25)]);

        shares.Split(200, [Stew, Soup]).Should().Equal(50, 150);
    }

    [Theory]
    [InlineData(10, new[] { 1.0, 1.0, 1.0 }, new[] { 4, 3, 3 })]
    [InlineData(11, new[] { 1.0, 1.0, 1.0 }, new[] { 4, 4, 3 })]
    [InlineData(7, new[] { 0.5, 1.5 }, new[] { 2, 5 })]
    [InlineData(5, new[] { 0.2, 1.0, 1.8 }, new[] { 0, 2, 3 })]
    public void Given_PartsThatAreNotWhole_When_Splitting_Then_TheLargestRemaindersGetTheRestAndThePartsAddUp(
        int value, double[] weights, int[] expected)
    {
        var parts = DishShares.Split(value, weights);

        parts.Should().Equal(expected);
    }

    [Fact]
    public void Given_EveryWeightZero_When_Splitting_Then_ThePartsAreEqual()
    {
        var parts = DishShares.Split(9, [0.0, 0.0, 0.0]);

        parts.Should().Equal(3, 3, 3);
    }

    [Fact]
    public void Given_NoDishes_When_Splitting_Then_ThereAreNoParts()
    {
        var parts = DishShares.Split(100, []);

        parts.Should().BeEmpty();
    }
}
