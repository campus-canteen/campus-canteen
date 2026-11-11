using System.Globalization;

namespace CampusCanteen.Evaluate;

/// <summary>
/// The command line: <c>--weeks 6 --db &lt;path&gt; --settings &lt;path&gt;</c>, all optional. Paths are relative to the current
/// folder, so the defaults work from the repository root (README §17).
/// </summary>
internal sealed record EvaluateOptions(int Weeks, string DatabasePath, string SettingsPath)
{
    public const string Usage =
        "Usage: dotnet run --project tools/CampusCanteen.Evaluate -- [--weeks 1..20 (6)] " +
        "[--db path (src/CampusCanteen.Api/canteen.db)] [--settings path (src/CampusCanteen.Api/appsettings.json)]";

    public static EvaluateOptions? Parse(IReadOnlyList<string> args)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i + 1 < args.Count; i += 2)
        {
            values[args[i]] = args[i + 1];
        }

        if (args.Count % 2 != 0 || values.Keys.Any(key => key is not ("--weeks" or "--db" or "--settings")))
        {
            return null;
        }

        var weeks = 6;
        if (values.TryGetValue("--weeks", out var text)
            && (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out weeks) || weeks is < 1 or > 20))
        {
            return null;
        }

        return new EvaluateOptions(
            weeks,
            values.GetValueOrDefault("--db", Path.Combine("src", "CampusCanteen.Api", "canteen.db")),
            values.GetValueOrDefault("--settings", Path.Combine("src", "CampusCanteen.Api", "appsettings.json")));
    }
}
