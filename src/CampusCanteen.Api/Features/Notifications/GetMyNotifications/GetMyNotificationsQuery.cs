namespace CampusCanteen.Api.Features.Notifications.GetMyNotifications;

/// <summary>The signed-in student and a 1-based page of their notifications.</summary>
public sealed record GetMyNotificationsQuery(Guid StudentId, int Page);
