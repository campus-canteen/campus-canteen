namespace CampusCanteen.Seed;

internal sealed record DaySummary(int Orders, int Cancelled, int CountedPortions);

/// <summary>What was written, for the SYNTHETIC report printed at the end.</summary>
internal sealed class SeedSummary(DateOnly from, DateOnly to)
{
    public DateOnly From { get; } = from;

    public DateOnly To { get; } = to;

    public int Days { get; private set; }

    public int Orders { get; private set; }

    public int Cancelled { get; private set; }

    public int CountedPortions { get; private set; }

    public int Smallest { get; private set; } = int.MaxValue;

    public int Largest { get; private set; }

    public void Add(DaySummary day)
    {
        ArgumentNullException.ThrowIfNull(day);
        Days++;
        Orders += day.Orders;
        Cancelled += day.Cancelled;
        CountedPortions += day.CountedPortions;
        Smallest = Math.Min(Smallest, day.CountedPortions);
        Largest = Math.Max(Largest, day.CountedPortions);
    }
}
