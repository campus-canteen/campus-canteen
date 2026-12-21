using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Features.Forecast.GetForecastBacktest;

/// <summary>
/// The weekly backtest (D73): the forecaster the API serves, each candidate's error over the weeks compared, and each
/// week's (oldest first). Errors are mean absolute errors in portions a day, unrounded; the candidates in a fixed order,
/// the served one first.
/// </summary>
public sealed record GetForecastBacktestResponse(
    string Served,
    IReadOnlyList<BacktestErrorResponse> Models,
    IReadOnlyList<BacktestWeekResponse> Weeks)
{
    public static GetForecastBacktestResponse From(string served, BacktestComparison comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);

        return new(
            served,
            comparison.Overall.Select(BacktestErrorResponse.From).ToArray(),
            comparison.Weeks.Select(week => new BacktestWeekResponse(week.WeekOf, week.Days, week.Errors.Select(BacktestErrorResponse.From).ToArray())).ToArray());
    }
}

/// <summary>One forecaster's error, by its name (<c>seasonal-naive</c>, <c>seasonal-median-5</c>, <c>ssa-w10-s60-rauto</c>).</summary>
public sealed record BacktestErrorResponse(string Model, double Mae)
{
    public static BacktestErrorResponse From(ForecasterError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return new(error.Forecaster, error.Mae);
    }
}

/// <summary>One week of the backtest: its Monday, the working days forecast, each candidate's error.</summary>
public sealed record BacktestWeekResponse(DateOnly WeekOf, int Days, IReadOnlyList<BacktestErrorResponse> Errors);
