namespace CampusCanteen.Api.Features.Notifications.MarkNotificationsRead;

/// <summary>The signed-in student marks some notifications read (<paramref name="Ids"/>), or every one (<paramref name="All"/>).</summary>
public sealed record MarkNotificationsReadCommand(Guid StudentId, IReadOnlyList<Guid>? Ids, bool All);
