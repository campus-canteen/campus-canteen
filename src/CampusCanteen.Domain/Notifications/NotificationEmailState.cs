namespace CampusCanteen.Domain.Notifications;

/// <summary>
/// Where a notification's email stands (D70). Every notification starts <see cref="Pending"/>; the background service
/// reads the student's choice when it sends, so a choice changed meanwhile counts.
/// </summary>
public enum NotificationEmailState
{
    /// <summary>Not looked at yet by the background service.</summary>
    Pending = 0,

    /// <summary>The student does not want this kind by email: none is sent.</summary>
    NotWanted = 1,

    Sent = 2,

    /// <summary>Every attempt failed; the notification stays in the centre.</summary>
    Failed = 3,
}
