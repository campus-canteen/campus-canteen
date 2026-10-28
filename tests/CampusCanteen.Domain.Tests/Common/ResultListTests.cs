namespace CampusCanteen.Domain.Tests.Common;

public class ResultListTests
{
    [Fact]
    public void Given_AllInputsValid_When_CreatingAll_Then_ReturnsEveryValueInOrder()
    {
        int[] inputs = [1, 2, 3];

        var result = ResultList.CreateAll(inputs, Positive);

        result.Value.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void Given_NoInputs_When_CreatingAll_Then_ReturnsAnEmptyList()
    {
        int[] inputs = [];

        var result = ResultList.CreateAll(inputs, Positive);

        result.Value.Should().BeEmpty();
    }

    [Fact]
    public void Given_SeveralInvalidInputs_When_CreatingAll_Then_ReturnsTheFirstError()
    {
        int[] inputs = [1, -2, -3];

        var result = ResultList.CreateAll(inputs, Positive);

        result.Error.Message.Should().Be("-2");
    }

    [Fact]
    public void Given_NullInputs_When_CreatingAll_Then_Throws()
    {
        var create = () => ResultList.CreateAll<int, int>(null!, Positive);

        create.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_NullFactory_When_CreatingAll_Then_Throws()
    {
        var create = () => ResultList.CreateAll<int, int>([1], null!);

        create.Should().Throw<ArgumentNullException>();
    }

    private static Result<int> Positive(int value) =>
        value > 0 ? value : Error.Validation("Test.NotPositive", $"{value}");
}
