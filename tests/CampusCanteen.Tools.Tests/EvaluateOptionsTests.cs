namespace CampusCanteen.Tools.Tests;

public sealed class EvaluateOptionsTests
{
    [Fact]
    public void Given_NoArguments_When_Parsing_Then_UsesTheExistingDefaults()
    {
        var options = EvaluateOptions.Parse([]);

        options.Should().BeEquivalentTo(new
        {
            Weeks = 6,
            DatabasePath = Path.Combine("src", "CampusCanteen.Api", "canteen.db"),
            SettingsPath = Path.Combine("src", "CampusCanteen.Api", "appsettings.json"),
        });
        options!.Variants.Should().ContainSingle().Which.Should().Be(new SsaOptions());
        options.MedianWeeks.Should().Equal(3);
    }

    [Fact]
    public void Given_MedianWeeks_When_Parsing_Then_ComparesAMedianForEach()
    {
        var options = EvaluateOptions.Parse(["--median-weeks", "2, 3,5"]);

        options!.MedianWeeks.Should().Equal(2, 3, 5);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("11")]
    [InlineData("3,x")]
    [InlineData("3,3")]
    public void Given_InvalidMedianWeeks_When_Parsing_Then_ReturnsNull(string weeks)
    {
        EvaluateOptions.Parse(["--median-weeks", weeks]).Should().BeNull();
    }

    [Fact]
    public void Given_SingleVariantFlags_When_Parsing_Then_CreatesThatSsaVariant()
    {
        var options = EvaluateOptions.Parse(["--window", "7", "--series", "28", "--rank", "3"]);

        options.Should().NotBeNull();
        options!.Variants.Should().ContainSingle().Which.Should().Be(new SsaOptions(7, 28, 3));
    }

    [Fact]
    public void Given_SweepFlags_When_Parsing_Then_CreatesTheCartesianProduct()
    {
        var options = EvaluateOptions.Parse(
            ["--windows", "5,7", "--series-lengths", "28,60", "--ranks", "auto,2"]);

        options.Should().NotBeNull();
        options!.Variants.Should().BeEquivalentTo(
        [
            new SsaOptions(5, 28, null),
            new SsaOptions(5, 28, 2),
            new SsaOptions(5, 60, null),
            new SsaOptions(5, 60, 2),
            new SsaOptions(7, 28, null),
            new SsaOptions(7, 28, 2),
            new SsaOptions(7, 60, null),
            new SsaOptions(7, 60, 2),
        ]);
    }

    [Fact]
    public void Given_ExistingWeekAndPathFlags_When_Parsing_Then_RemainsBackwardsCompatible()
    {
        var options = EvaluateOptions.Parse(["--weeks", "4", "--db", "history.db", "--settings", "settings.json"]);

        options.Should().BeEquivalentTo(new
        {
            Weeks = 4,
            DatabasePath = "history.db",
            SettingsPath = "settings.json",
        });
        options!.Variants.Should().ContainSingle();
    }

    [Theory]
    [InlineData("--window", "1")]
    [InlineData("--series", "10")]
    [InlineData("--rank", "0")]
    [InlineData("--windows", "5,7", "--rank", "5")]
    [InlineData("--series-lengths", "5")]
    [InlineData("--ranks", "auto,invalid")]
    public void Given_InvalidVariantFlags_When_Parsing_Then_ReturnsNull(params string[] args)
    {
        EvaluateOptions.Parse(args).Should().BeNull();
    }
}
