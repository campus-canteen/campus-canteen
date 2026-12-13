namespace CampusCanteen.Infrastructure.Persistence.Queries;

/// <summary>The portions of one dish turned away sold out on one day (<see cref="ReportQueries.TurnedAway"/>, R19).</summary>
internal sealed class TurnedAwayCount
{
    public DateOnly MenuDate { get; init; }

    public Guid MenuItemId { get; init; }

    public int Portions { get; init; }
}
