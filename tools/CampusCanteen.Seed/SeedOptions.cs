using System.Globalization;

namespace CampusCanteen.Seed;

/// <summary>
/// The command line: <c>--weeks 26 --seed 42 --db &lt;path&gt; --settings &lt;path&gt;</c>, all optional. Paths are relative to
/// the current folder, so the defaults work from the repository root (README §17).
/// </summary>
internal sealed record SeedOptions(
    int Weeks,
    int Seed,
    string DatabasePath,
    string SettingsPath,
    IReadOnlyList<int>? ExamWeeks)
{
    public const string Usage =
        "Usage: dotnet run --project tools/CampusCanteen.Seed -- [--weeks 1..52 (26)] [--seed n (42)] " +
        "[--db path (src/CampusCanteen.Api/canteen.db)] [--settings path (src/CampusCanteen.Api/appsettings.json)] " +
        "[--exam-weeks week,week (1-based; default 5,6)]";

    public static SeedOptions? Parse(IReadOnlyList<string> args)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i + 1 < args.Count; i += 2)
        {
            values[args[i]] = args[i + 1];
        }

        if (args.Count % 2 != 0 || values.Keys.Any(key => key is not ("--weeks" or "--seed" or "--db" or "--settings" or "--exam-weeks")))
        {
            return null;
        }

        var weeks = Number(values, "--weeks", 26);
        var seed = Number(values, "--seed", 42);
        if (weeks is null or < 1 or > 52 || seed is null)
        {
            return null;
        }

        var examWeeks = values.TryGetValue("--exam-weeks", out var examWeeksText)
            ? ParseExamWeeks(examWeeksText, weeks.Value)
            : null;
        if (values.ContainsKey("--exam-weeks") && examWeeks is null)
        {
            return null;
        }

        return new SeedOptions(
            weeks.Value,
            seed.Value,
            values.GetValueOrDefault("--db", Path.Combine("src", "CampusCanteen.Api", "canteen.db")),
            values.GetValueOrDefault("--settings", Path.Combine("src", "CampusCanteen.Api", "appsettings.json")),
            examWeeks);
    }

    private static int[]? ParseExamWeeks(string text, int weeks)
    {
        var tokens = text.Split(',', StringSplitOptions.TrimEntries);
        var examWeeks = new List<int>();
        foreach (var token in tokens)
        {
            if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var examWeek)
                || examWeek < 1 || examWeek > weeks)
            {
                return null;
            }

            examWeeks.Add(examWeek);
        }

        return examWeeks.Count > 0 && examWeeks.Distinct().Count() == examWeeks.Count ? [.. examWeeks] : null;
    }

    private static int? Number(Dictionary<string, string> values, string key, int fallback) =>
        !values.TryGetValue(key, out var text) ? fallback
        : int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number
        : null;
}
