namespace CampusCanteen.Forecasting;

/// <summary>
/// The daily demand the forecast learns from (README §8.4, D6). Infrastructure implements it over the same query as
/// <c>GetDailyReport</c>, so the forecast and the report always count portions the same way.
/// </summary>
public interface IDemandSeriesSource
{
    /// <summary>One <see cref="DemandDay"/> per menu date in [<paramref name="from"/>, <paramref name="to"/>] that has counted portions, oldest first. Days without any are left out.</summary>
    Task<IReadOnlyList<DemandDay>> GetDailyTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}
