using System.ComponentModel.DataAnnotations;

namespace CampusCanteen.Api.Common;

/// <summary>
/// Which forecaster answers <c>GetDemandForecast</c> (README §8.3): SSA (<c>MlNet</c>), the seasonal-naive baseline, or
/// the deterministic fake. Whatever is picked, the baseline is the fallback.
/// </summary>
public enum AiProvider
{
    Baseline,

    Fake,

    MlNet,
}

/// <summary>The <c>Ai</c> section of <c>appsettings.json</c> (README §10, D37).</summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public AiProvider Provider { get; init; } = AiProvider.Baseline;

    /// <summary>How many working days of history the forecast reads at most (26 weeks).</summary>
    [Range(5, 520)]
    public int HistoryWorkingDays { get; init; } = 130;

    /// <summary>The SSA trajectory window in working days.</summary>
    [Range(2, int.MaxValue)]
    public int WindowSize { get; init; } = 10;

    /// <summary>The number of working days retained by SSA; must exceed <see cref="WindowSize"/>.</summary>
    [Range(3, int.MaxValue)]
    public int SeriesLength { get; init; } = 60;

    /// <summary>The SSA subspace rank, or null to let ML.NET select it automatically.</summary>
    [Range(1, int.MaxValue)]
    public int? Rank { get; init; }

    /// <summary>A name we choose for this machine in the forecast log; never the computer's own name.</summary>
    public string HostLabel { get; init; } = "unnamed";
}
