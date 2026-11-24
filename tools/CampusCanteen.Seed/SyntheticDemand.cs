namespace CampusCanteen.Seed;

/// <summary>
/// SYNTHETIC: how many portions students eat on a working day (README §10.3). A weekday shape (Monday high, Friday low),
/// a slow upward trend, an exam-period dip (weeks 5 and 6 of the range) and noise, all from one seeded
/// <see cref="Random"/>, so the same seed on the same day gives the same history.
/// </summary>
internal sealed class SyntheticDemand(Random random, IReadOnlyList<int>? examWeeks = null)
{
    private const double BasePortions = 380;
    private const double TrendPerWorkingDay = 0.001;
    public const double ExamDipFactor = 0.65;
    private const double Noise = 0.06;

    private readonly HashSet<int>? _examWeeks = examWeeks?.ToHashSet();

    private static readonly Dictionary<DayOfWeek, double> Weekday = new()
    {
        [DayOfWeek.Monday] = 1.15,
        [DayOfWeek.Tuesday] = 1.05,
        [DayOfWeek.Wednesday] = 1.00,
        [DayOfWeek.Thursday] = 0.95,
        [DayOfWeek.Friday] = 0.80,
    };

    /// <param name="date">A working day of the range.</param>
    /// <param name="index">Its position among the range's working days, from 0.</param>
    /// <param name="week">Its week within the range, from 0.</param>
    public int PortionsFor(DateOnly date, int index, int week)
    {
        var trend = 1 + (TrendPerWorkingDay * index);
        var isExamWeek = _examWeeks is null ? week is 4 or 5 : _examWeeks.Contains(week + 1);
        var exam = isExamWeek ? ExamDipFactor : 1;
        var noise = 1 + (((random.NextDouble() * 2) - 1) * Noise);
        return (int)Math.Round(BasePortions * Weekday[date.DayOfWeek] * trend * exam * noise);
    }
}
