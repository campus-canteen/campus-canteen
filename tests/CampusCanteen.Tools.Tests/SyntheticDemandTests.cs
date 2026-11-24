namespace CampusCanteen.Tools.Tests;

public sealed class SyntheticDemandTests
{
    private static readonly DateOnly Monday = new(2026, 1, 5);

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Given_DefaultExamRegime_When_GeneratingAnExamWeek_Then_AppliesTheExistingDip(int week)
    {
        var normal = new SyntheticDemand(new Random(42)).PortionsFor(Monday, 20, 3);
        var exam = new SyntheticDemand(new Random(42)).PortionsFor(Monday, 20, week);

        exam.Should().BeLessThan(normal);
    }

    [Fact]
    public void Given_CustomExamWeeks_When_GeneratingDemand_Then_OverridesOnlyThoseWeeks()
    {
        var demand = new SyntheticDemand(new Random(42), [22]);
        var ordinaryWeek = demand.PortionsFor(Monday, 20, 4);
        var selectedExamWeek = demand.PortionsFor(Monday, 20, 21);
        var defaultExamWeek = new SyntheticDemand(new Random(42)).PortionsFor(Monday, 20, 4);

        ordinaryWeek.Should().BeGreaterThan(defaultExamWeek);
        selectedExamWeek.Should().BeLessThan(ordinaryWeek);
    }
}
