// Evaluate tool (README §10.6, §17, ml-forecasting skill): does SSA or a seasonal median beat "the same weekday last
// week" on this canteen's history (D73)? A rolling backtest with the very forecasters and series the API uses. Read-only. From the repo root:
//   dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 6
using System.Globalization;

using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Evaluate;
using CampusCanteen.Forecasting;
using CampusCanteen.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var options = EvaluateOptions.Parse(args);
if (options is null)
{
    Console.Error.WriteLine(EvaluateOptions.Usage);
    return 1;
}

if (!File.Exists(options.SettingsPath) || !File.Exists(options.DatabasePath))
{
    Console.Error.WriteLine($"Not found: {Path.GetFullPath(options.SettingsPath)} or {Path.GetFullPath(options.DatabasePath)}. Run from the repository root (and seed first), or pass --settings / --db.");
    return 1;
}

var settings = new ConfigurationBuilder().AddJsonFile(Path.GetFullPath(options.SettingsPath)).Build();
var timeZone = TimeZoneInfo.FindSystemTimeZoneById(settings["Canteen:TimeZone"] ?? "Europe/Bucharest");
var calendar = new WorkingDayCalendar(settings.GetSection("Canteen:Holidays").GetChildren()
    .Select(holiday => DateOnly.Parse(holiday.Value!, CultureInfo.InvariantCulture)));
var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(TimeProvider.System.GetUtcNow(), timeZone).DateTime);

var database = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Canteen"] = $"Data Source={Path.GetFullPath(options.DatabasePath)}" })
    .Build();
await using var services = new ServiceCollection().AddInfrastructure(database).BuildServiceProvider();
using var scope = services.CreateScope();

// The same series as the API (D6 counting, D38 ends dropped), up to yesterday: every day before today is finished.
var totals = await scope.ServiceProvider.GetRequiredService<IDemandSeriesSource>()
    .GetDailyTotalsAsync(new DateOnly(2000, 1, 1), today.AddDays(-1), CancellationToken.None);
if (totals.Count == 0)
{
    Console.Error.WriteLine("No orders in this database: nothing to evaluate. Seed it first (README §17).");
    return 2;
}

var series = new ForecastPlan(totals[0].Date, totals[^1].Date, []).Series(totals, calendar);
var dates = calendar.Between(series.From!.Value, series.To!.Value);
var synthetic = (await scope.ServiceProvider.GetRequiredService<IMenuItemRepository>().GetAllAsync(CancellationToken.None))
    .Any(item => item.Name.Contains("SYNTHETIC", StringComparison.Ordinal));
var label = synthetic ? "SYNTHETIC data" : "real data";

IDemandForecaster[] forecasters =
[
    .. options.Variants.Select(variant => new SsaDemandForecaster(variant)),
    .. options.MedianWeeks.Select(weeks => new SeasonalMedianForecaster(weeks)),
    new SeasonalNaiveForecaster(),
];
var results = forecasters.Select(forecaster => Backtest.Run(dates, series.Values, options.Weeks, forecaster)).ToArray();

Console.WriteLine($"Demand forecast evaluation (README §10.6), {label}: {Path.GetFullPath(options.DatabasePath)}");
Console.WriteLine($"Series: {series.Values.Length} working days, {series.From:yyyy-MM-dd} to {series.To:yyyy-MM-dd}. Backtest: the last {options.Weeks} weeks, each forecast from every working day before it.");
Console.WriteLine();
Report.Print(results);

// Censored demand (README §10.7, R19, D47): the series counts the portions served, so a sold-out day's actual is lower
// than what students wanted by what the dish turned away. Shown so a result can be read with it; never added to the series.
var evaluatedFrom = Backtest.WeekOf(series.To.Value).AddDays(-7 * (options.Weeks - 1));
var turnedAway = (await scope.ServiceProvider.GetRequiredService<IDishDemandSource>()
        .GetMenuDishesAsync(evaluatedFrom, series.To.Value, CancellationToken.None))
    .Where(dish => dish.TurnedAway > 0)
    .ToList();
Console.WriteLine();
Console.WriteLine($"Turned away sold out (R19) from {evaluatedFrom:yyyy-MM-dd}: {turnedAway.Sum(dish => dish.TurnedAway)} portions on {turnedAway.Select(dish => dish.Date).Distinct().Count()} days. The actuals above leave them out.");
return 0;
