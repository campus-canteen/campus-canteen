namespace CampusCanteen.Forecasting;

/// <summary>The portions counted for one menu date (D6: non-cancelled orders, no-shows included).</summary>
public sealed record DemandDay(DateOnly Date, int Portions);
