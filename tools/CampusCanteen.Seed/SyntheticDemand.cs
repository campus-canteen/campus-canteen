namespace CampusCanteen.Seed;

/// <summary>
/// SYNTHETIC: how many portions students eat on a working day (README §10.3). A weekday shape (Monday high, Friday low),
/// a slow upward trend, an exam-period dip (weeks 5 and 6 of the range) and noise, all from one seeded
/// <see cref="Random"/>, so the same seed on the same day gives the same history.
/// </summary>
internal sealed class SyntheticDemand(Random random)
{
    private const double BasePortions = 380;
    private const double TrendPerWorkingDay = 0.001;
    private const double ExamDip = 0.65;
    private const double Noise = 0.06;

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
        var exam = week is 4 or 5 ? ExamDip : 1;
        var noise = 1 + (((random.NextDouble() * 2) - 1) * Noise);
        return (int)Math.Round(BasePortions * Weekday[date.DayOfWeek] * trend * exam * noise);
    }
}
