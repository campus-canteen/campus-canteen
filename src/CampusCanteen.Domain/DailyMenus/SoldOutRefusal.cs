namespace CampusCanteen.Domain.DailyMenus;

/// <summary>
/// A student turned away because a dish was sold out (R19, D47): <c>PlaceOrder</c>'s <c>DailyMenu.SoldOut</c>, with the
/// portions asked for. One per student, dish and menu date: a retry adds nothing. It is demand the canteen could not
/// serve, so the day report shows it and the per-dish forecast adds it back to the dish's portions (D45, README §10.7).
/// </summary>
public sealed record SoldOutRefusal(DateOnly MenuDate, Guid MenuItemId, Guid StudentId, int Portions, DateTime AtUtc);

/// <summary>
/// Where refusals are recorded (Infrastructure: the <c>SoldOutRefusals</c> table). Like the forecast log, it saves on
/// its own, outside the request's unit of work, so it never touches the menu's stock or its concurrency token; the
/// first refusal of a student, dish and date is kept, a later one is ignored, and a failed write never changes the
/// answer the student gets (R19).
/// </summary>
public interface ISoldOutLog
{
    Task RecordAsync(SoldOutRefusal refusal, CancellationToken cancellationToken = default);
}
