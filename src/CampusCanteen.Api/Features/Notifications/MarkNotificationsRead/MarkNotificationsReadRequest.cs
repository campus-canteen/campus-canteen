namespace CampusCanteen.Api.Features.Notifications.MarkNotificationsRead;

/// <summary>The body: <c>ids</c> to mark, or <c>all: true</c>. The student is the signed-in account (D42).</summary>
public sealed record MarkNotificationsReadRequest(IReadOnlyList<Guid>? Ids, bool? All)
{
    public MarkNotificationsReadCommand ToCommand(Guid studentId) => new(studentId, Ids, All ?? false);
}
