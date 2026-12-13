namespace CampusCanteen.Seed;

/// <summary>
/// SYNTHETIC: which picked-up orders students rate, and whether they liked each dish (R31, D65; README §10.3). It draws
/// from its <b>own</b> seeded <see cref="Random"/>, never the one that plans the orders, so adding ratings leaves the
/// order history of a seed exactly as it was (README §10.6's Evaluate numbers were measured on it).
/// </summary>
internal sealed class SyntheticRatings(Random random)
{
    /// <summary>About 40 % of picked-up orders are rated: most students never rate.</summary>
    public const double RatedShare = 0.40;

    /// <summary>The ratings' own stream, derived from the seed, so the same seed gives the same ratings.</summary>
    public static Random StreamFor(int seed) => new(unchecked((seed * 31) + 7));

    /// <summary>Whether a picked-up order is rated at all.</summary>
    public bool Rates() => random.NextDouble() < RatedShare;

    /// <summary>Thumbs up (<c>true</c>) with probability <paramref name="likedShare"/>, else thumbs down.</summary>
    public bool Likes(double likedShare) => random.NextDouble() < likedShare;
}
