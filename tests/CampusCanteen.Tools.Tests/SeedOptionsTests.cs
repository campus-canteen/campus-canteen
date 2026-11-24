namespace CampusCanteen.Tools.Tests;

public sealed class SeedOptionsTests
{
    [Fact]
    public void Given_NoExamWeeksFlag_When_Parsing_Then_LeavesTheDefaultRegimeSelected()
    {
        var options = SeedOptions.Parse(["--weeks", "26", "--seed", "42"]);

        options.Should().NotBeNull();
        options!.ExamWeeks.Should().BeNull();
    }

    [Fact]
    public void Given_ExamWeeksFlag_When_Parsing_Then_ReturnsTheOneBasedWeeks()
    {
        var options = SeedOptions.Parse(["--weeks", "26", "--seed", "99", "--exam-weeks", "22,23"]);

        options.Should().NotBeNull();
        options!.ExamWeeks.Should().Equal(22, 23);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("27")]
    [InlineData("22,22")]
    [InlineData("22,,23")]
    [InlineData("not-a-week")]
    public void Given_InvalidExamWeeks_When_Parsing_Then_ReturnsNull(string examWeeks)
    {
        SeedOptions.Parse(["--weeks", "26", "--exam-weeks", examWeeks]).Should().BeNull();
    }
}
