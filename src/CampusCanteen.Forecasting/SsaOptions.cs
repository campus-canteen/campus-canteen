namespace CampusCanteen.Forecasting;

public sealed record SsaOptions(
    int WindowSize = 10,
    int SeriesLength = 60,
    int? Rank = null,
    float ConfidenceLevel = 0.95f)
{
    public int MinimumHistory => (2 * WindowSize) + 1;
}
