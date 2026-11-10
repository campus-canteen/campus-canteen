using System.Globalization;

namespace CampusCanteen.Seed;

/// <summary>
/// The command line: <c>--weeks 26 --seed 42 --db &lt;path&gt; --settings &lt;path&gt;</c>, all optional. Paths are relative to
/// the current folder, so the defaults work from the repository root (README §17).
/// </summary>
internal sealed record SeedOptions(int Weeks, int Seed, string DatabasePath, string SettingsPath)
{
    public const string Usage =
        "Usage: dotnet run --project tools/CampusCanteen.Seed -- [--weeks 1..52 (26)] [--seed n (42)] " +
        "[--db path (src/CampusCanteen.Api/canteen.db)] [--settings path (src/CampusCanteen.Api/appsettings.json)]";

    public static SeedOptions? Parse(IReadOnlyList<string> args)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i + 1 < args.Count; i += 2)
        {
            values[args[i]] = args[i + 1];
        }

        if (args.Count % 2 != 0 || values.Keys.Any(key => key is not ("--weeks" or "--seed" or "--db" or "--settings")))
        {
            return null;
        }

        var weeks = Number(values, "--weeks", 26);
        var seed = Number(values, "--seed", 42);
        if (weeks is null or < 1 or > 52 || seed is null)
        {
            return null;
        }

        return new SeedOptions(
            weeks.Value,
            seed.Value,
            values.GetValueOrDefault("--db", Path.Combine("src", "CampusCanteen.Api", "canteen.db")),
            values.GetValueOrDefault("--settings", Path.Combine("src", "CampusCanteen.Api", "appsettings.json")));
    }

    private static int? Number(Dictionary<string, string> values, string key, int fallback) =>
        !values.TryGetValue(key, out var text) ? fallback
        : int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number
        : null;
}
