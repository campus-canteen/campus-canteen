// Seed tool (README §10.3, §17, ml-forecasting skill): writes a SYNTHETIC order history into a canteen database, so the
// demand forecast has a series to learn from. Run from the repository root:
//   dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42
// With --dev-accounts it writes this machine's development credentials instead (D69, F8; README §17):
//   dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts
using System.Globalization;

using CampusCanteen.Infrastructure;
using CampusCanteen.Seed;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

if (args.Length > 0 && args[0] == DevAccountsOptions.Flag)
{
    return DevAccountsCommand.Run(DevAccountsOptions.Parse(args));
}

var options = SeedOptions.Parse(args);
if (options is null)
{
    Console.Error.WriteLine(SeedOptions.Usage);
    return 1;
}

if (!File.Exists(options.SettingsPath))
{
    Console.Error.WriteLine($"Settings not found: {Path.GetFullPath(options.SettingsPath)}. Run from the repository root, or pass --settings.");
    return 1;
}

var settings = new ConfigurationBuilder().AddJsonFile(Path.GetFullPath(options.SettingsPath)).Build();
var calendar = new SeedCalendar(
    TimeZoneInfo.FindSystemTimeZoneById(settings["Canteen:TimeZone"] ?? "Europe/Bucharest"),
    TimeOnly.Parse(settings["Canteen:OrderCutoffLocal"] ?? "10:00", CultureInfo.InvariantCulture),
    settings.GetSection("Canteen:Holidays").GetChildren()
        .Select(holiday => DateOnly.Parse(holiday.Value!, CultureInfo.InvariantCulture)).ToHashSet());

var database = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Canteen"] = $"Data Source={Path.GetFullPath(options.DatabasePath)}" })
    .Build();
await using var services = new ServiceCollection().AddInfrastructure(database).BuildServiceProvider();
services.MigrateDatabase();

var days = calendar.WorkingDaysBefore(calendar.Today(TimeProvider.System), options.Weeks);
var seeder = new Seeder(
    services,
    calendar,
    new Random(options.Seed),
    options.ExamWeeks,
    new SyntheticRatings(SyntheticRatings.StreamFor(options.Seed)));
var existing = await seeder.CountMenusAsync(days[0], days[^1], CancellationToken.None);
if (existing > 0)
{
    Console.Error.WriteLine($"{existing} daily menus already exist between {days[0]:yyyy-MM-dd} and {days[^1]:yyyy-MM-dd} in {Path.GetFullPath(options.DatabasePath)}.");
    Console.Error.WriteLine("SYNTHETIC history is never mixed into existing days: stop the API, delete that canteen.db and run again.");
    return 2;
}

Console.WriteLine($"Seeding SYNTHETIC history: {options.Weeks} weeks, seed {options.Seed}, into {Path.GetFullPath(options.DatabasePath)} ...");
var activeExamWeeks = options.ExamWeeks is null ? "5, 6 (default)" : string.Join(", ", options.ExamWeeks);
Console.WriteLine($"Demand regime: exam dip factor {SyntheticDemand.ExamDipFactor.ToString("0.00", CultureInfo.InvariantCulture)} in weeks {activeExamWeeks} (1-based from the range start).");
var summary = await seeder.RunAsync(days, CancellationToken.None);

Console.WriteLine($"""
    SYNTHETIC history written (seed {options.Seed}):
      working days   {summary.Days} ({summary.From:yyyy-MM-dd} to {summary.To:yyyy-MM-dd}; weekends and Canteen:Holidays skipped)
      orders         {summary.Orders} ({summary.Cancelled} cancelled)
      portions/day   {summary.Smallest} to {summary.Largest} counted (cancelled excluded, D6); {summary.CountedPortions} in all
      ratings        {summary.Ratings} on picked-up orders ({summary.ThumbsUpPercent} % thumbs up), SYNTHETIC
      dishes         4, named "... (SYNTHETIC)", with SYNTHETIC descriptions and allergens
    """);
return 0;
