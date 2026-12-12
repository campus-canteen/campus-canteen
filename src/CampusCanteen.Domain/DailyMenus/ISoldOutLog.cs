namespace CampusCanteen.Domain.DailyMenus;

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
