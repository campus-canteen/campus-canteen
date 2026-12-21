using System.Globalization;

using CampusCanteen.Forecasting;

namespace CampusCanteen.Evaluate;

/// <summary>
/// The command line: backtest duration and paths, a single SSA variant or a sweep of variant settings, and the weeks
/// each seasonal median looks back (D73). Paths are relative to the current folder, so the defaults work from the
/// repository root (README §17).
/// </summary>
internal sealed record EvaluateOptions(
    int Weeks,
    string DatabasePath,
    string SettingsPath,
    IReadOnlyList<SsaOptions> Variants)
{
    /// <summary>The longest look-back a seasonal median may take.</summary>
    public const int MaxMedianWeeks = 10;

    /// <summary>The seasonal medians to compare, by the weeks each looks back (D73); the served one's by default.</summary>
    public IReadOnlyList<int> MedianWeeks { get; init; } = [SeasonalMedianForecaster.DefaultWeeks];

    public const string Usage =
        "Usage: dotnet run --project tools/CampusCanteen.Evaluate -- [--weeks 1..20 (6)] " +
        "[--db path (src/CampusCanteen.Api/canteen.db)] [--settings path (src/CampusCanteen.Api/appsettings.json)] " +
        "[--window n | --windows n,n] [--series n | --series-lengths n,n] [--rank n|auto | --ranks n|auto,n] " +
        "[--median-weeks n,n (3; each 1..10)]";

    private static readonly HashSet<string> SupportedFlags =
        ["--weeks", "--db", "--settings", "--window", "--windows", "--series", "--series-lengths", "--rank", "--ranks", "--median-weeks"];

    public static EvaluateOptions? Parse(IReadOnlyList<string> args)
    {
        var values = ParseValues(args);
        var weeks = values is null ? null : ParseWeeks(values);
        var variants = values is null ? null : ParseVariants(values);
        var medianWeeks = values is null ? null : ParseMedianWeeks(values);
        if (values is null || weeks is null || variants is null || medianWeeks is null)
        {
            return null;
        }

        return new EvaluateOptions(
            weeks.Value,
            values.GetValueOrDefault("--db", Path.Combine("src", "CampusCanteen.Api", "canteen.db")),
            values.GetValueOrDefault("--settings", Path.Combine("src", "CampusCanteen.Api", "appsettings.json")),
            variants)
        {
            MedianWeeks = medianWeeks,
        };
    }

    private static Dictionary<string, string>? ParseValues(IReadOnlyList<string> args)
    {
        if (args.Count % 2 != 0)
        {
            return null;
        }

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Count; i += 2)
        {
            if (!SupportedFlags.Contains(args[i]) || !values.TryAdd(args[i], args[i + 1]))
            {
                return null;
            }
        }

        return values;
    }

    private static int? ParseWeeks(Dictionary<string, string> values)
    {
        if (!values.TryGetValue("--weeks", out var text))
        {
            return 6;
        }

        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var weeks) && weeks is >= 1 and <= 20
            ? weeks
            : null;
    }

    private static SsaOptions[]? ParseVariants(Dictionary<string, string> values)
    {
        var windows = Integers(values, "--window", "--windows", 10);
        var seriesLengths = Integers(values, "--series", "--series-lengths", 60);
        var ranks = Ranks(values, "--rank", "--ranks");
        if (windows is null || seriesLengths is null || ranks is null || !AreValidVariants(windows, seriesLengths, ranks))
        {
            return null;
        }

        var variants = windows
            .SelectMany(window => seriesLengths.SelectMany(seriesLength =>
                ranks.Select(rank => new SsaOptions(window, seriesLength, rank))))
            .ToArray();

        return variants;
    }

    private static int[]? ParseMedianWeeks(Dictionary<string, string> values)
    {
        if (!values.TryGetValue("--median-weeks", out var text))
        {
            return [SeasonalMedianForecaster.DefaultWeeks];
        }

        var weeks = new List<int>();
        foreach (var token in text.Split(',', StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var week) || week is < 1 or > MaxMedianWeeks)
            {
                return null;
            }

            weeks.Add(week);
        }

        return weeks.Distinct().Count() == weeks.Count ? [.. weeks] : null;
    }

    private static bool AreValidVariants(int[] windows, int[] seriesLengths, int?[] ranks) =>
        windows.All(window => window >= 2 && seriesLengths.All(seriesLength => seriesLength > window)
            && ranks.All(rank => rank is null || rank is >= 1 && rank < window));

    private static int[]? Integers(Dictionary<string, string> values, string single, string multiple, int fallback)
    {
        var tokens = Tokens(values, single, multiple, fallback.ToString(CultureInfo.InvariantCulture));
        if (tokens is null || values.ContainsKey(single) && tokens.Length != 1)
        {
            return null;
        }

        var numbers = new List<int>();
        foreach (var token in tokens)
        {
            if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            {
                return null;
            }

            numbers.Add(number);
        }

        return numbers.Distinct().Count() == numbers.Count ? [.. numbers] : null;
    }

    private static int?[]? Ranks(Dictionary<string, string> values, string single, string multiple)
    {
        var tokens = Tokens(values, single, multiple, "auto");
        if (tokens is null || values.ContainsKey(single) && tokens.Length != 1)
        {
            return null;
        }

        var ranks = new List<int?>();
        foreach (var token in tokens)
        {
            if (string.Equals(token, "auto", StringComparison.OrdinalIgnoreCase))
            {
                ranks.Add(null);
            }
            else if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var rank))
            {
                ranks.Add(rank);
            }
            else
            {
                return null;
            }
        }

        return ranks.Distinct().Count() == ranks.Count ? [.. ranks] : null;
    }

    private static string[]? Tokens(Dictionary<string, string> values, string single, string multiple, string fallback)
    {
        if (values.ContainsKey(single) && values.ContainsKey(multiple))
        {
            return null;
        }

        var flag = values.ContainsKey(single) ? single : values.ContainsKey(multiple) ? multiple : null;
        return flag is null ? [fallback] : values[flag].Split(',', StringSplitOptions.TrimEntries);
    }
}
