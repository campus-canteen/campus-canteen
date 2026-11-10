namespace CampusCanteen.Forecasting;

/// <summary>
/// What one forecast request reads and answers, from the canteen's today (README §10.3, ml-forecasting skill): the
/// history may reach the last <b>finished</b> working day (today once its cutoff has passed, else the working day
/// before) and goes back <c>historyWorkingDays</c> working days; the targets are the next <c>days</c> working days
/// after today. Pure calendar arithmetic, no clock.
/// </summary>
public sealed record ForecastPlan(DateOnly HistoryFrom, DateOnly HistoryTo, IReadOnlyList<DateOnly> Targets)
{
    public static ForecastPlan For(DateOnly today, bool todayClosed, int days, int historyWorkingDays, WorkingDayCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(historyWorkingDays, 1);

        var historyTo = todayClosed && calendar.IsWorkingDay(today) ? today : calendar.Previous(today);
        var historyFrom = historyTo;
        for (var i = 1; i < historyWorkingDays; i++)
        {
            historyFrom = calendar.Previous(historyFrom);
        }

        var targets = new List<DateOnly> { calendar.Next(today) };
        while (targets.Count < days)
        {
            targets.Add(calendar.Next(targets[^1]));
        }

        return new ForecastPlan(historyFrom, historyTo, targets);
    }

    /// <summary>
    /// The history as one value per working day, oldest first. Working days without counted portions at either end are
    /// dropped (no menu yet, or none today: no data is not zero demand); one inside the range counts as 0.
    /// </summary>
    public DemandSeries Series(IEnumerable<DemandDay> totals, WorkingDayCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(totals);
        ArgumentNullException.ThrowIfNull(calendar);

        var byDate = totals.ToDictionary(day => day.Date, day => day.Portions);
        var days = calendar.Between(HistoryFrom, HistoryTo)
            .SkipWhile(date => !byDate.ContainsKey(date))
            .Reverse().SkipWhile(date => !byDate.ContainsKey(date)).Reverse()
            .ToList();
        return days.Count == 0
            ? new DemandSeries(null, null, [])
            : new DemandSeries(days[0], days[^1], [.. days.Select(date => byDate.GetValueOrDefault(date))]);
    }

    /// <summary>
    /// How many working days a forecaster must forecast after the series so the last <see cref="Targets"/> are covered;
    /// the response keeps the last <c>Targets.Count</c> of them. With no series, just the targets.
    /// </summary>
    public int Steps(DemandSeries series, WorkingDayCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(calendar);

        return series.To is { } last ? calendar.Between(calendar.Next(last), Targets[^1]).Count : Targets.Count;
    }
}

/// <summary>The working-day values a forecaster learns from, oldest first; <see cref="From"/> and <see cref="To"/> are <c>null</c> when there are none.</summary>
public sealed record DemandSeries(DateOnly? From, DateOnly? To, int[] Values);
