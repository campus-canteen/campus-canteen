namespace CampusCanteen.Api.Features.Notifications.GetMyNotifications;

/// <summary>The optional <c>page</c> from the query string, bound with <c>[AsParameters]</c>; the student is the signed-in account (D42).</summary>
public sealed record GetMyNotificationsRequest(int? Page)
{
    public GetMyNotificationsQuery ToQuery(Guid studentId) => new(studentId, Page ?? 1);
}
