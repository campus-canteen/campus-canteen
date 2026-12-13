namespace CampusCanteen.Tools.Tests;

public sealed class SyntheticRatingsTests
{
    private const int Draws = 10_000;

    [Fact]
    public void Given_TheSameSeed_When_Drawing_Then_GivesTheSameSequence()
    {
        var first = new SyntheticRatings(SyntheticRatings.StreamFor(42));
        var second = new SyntheticRatings(SyntheticRatings.StreamFor(42));

        var firstDraws = Enumerable.Range(0, 200).Select(_ => (first.Rates(), first.Likes(0.7))).ToList();
        var secondDraws = Enumerable.Range(0, 200).Select(_ => (second.Rates(), second.Likes(0.7))).ToList();

        firstDraws.Should().Equal(secondDraws);
    }

    [Fact]
    public void Given_TheSeed_When_MakingTheRatingsStream_Then_DiffersFromTheOrdersStream()
    {
        var orders = new Random(42);
        var ratings = SyntheticRatings.StreamFor(42);

        var fromRatings = Enumerable.Range(0, 20).Select(_ => ratings.Next()).ToList();

        fromRatings.Should().NotEqual(Enumerable.Range(0, 20).Select(_ => orders.Next()));
    }

    [Fact]
    public void Given_ManyDraws_When_AskingWhetherAnOrderIsRated_Then_AboutTheRatedShareAre()
    {
        var ratings = new SyntheticRatings(SyntheticRatings.StreamFor(42));

        var rated = Enumerable.Range(0, Draws).Count(_ => ratings.Rates());

        ((double)rated / Draws).Should().BeApproximately(SyntheticRatings.RatedShare, 0.02);
    }

    [Fact]
    public void Given_ALikedShareOf80Percent_When_DrawingManyRatings_Then_AboutThatShareAreThumbsUp()
    {
        var ratings = new SyntheticRatings(SyntheticRatings.StreamFor(42));

        var liked = Enumerable.Range(0, Draws).Count(_ => ratings.Likes(0.8));

        ((double)liked / Draws).Should().BeApproximately(0.8, 0.02);
    }

    [Fact]
    public void Given_ALikedShareOfZero_When_DrawingManyRatings_Then_NoneIsThumbsUp()
    {
        var ratings = new SyntheticRatings(SyntheticRatings.StreamFor(42));

        var liked = Enumerable.Range(0, Draws).Count(_ => ratings.Likes(0));

        liked.Should().Be(0);
    }

    [Fact]
    public void Given_ALikedShareOfOne_When_DrawingManyRatings_Then_EveryOneIsThumbsUp()
    {
        var ratings = new SyntheticRatings(SyntheticRatings.StreamFor(42));

        var liked = Enumerable.Range(0, Draws).Count(_ => ratings.Likes(1));

        liked.Should().Be(Draws);
    }
}
