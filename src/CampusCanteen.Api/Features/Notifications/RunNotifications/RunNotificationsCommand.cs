namespace CampusCanteen.Api.Features.Notifications.RunNotifications;

/// <summary>One run of the background service (D70): no input, the clock and the stored notifications decide.</summary>
public sealed record RunNotificationsCommand;

/// <summary>What one run did: reminders written (R42), emails sent, not wanted, and those that failed this time.</summary>
public sealed record RunNotificationsOutcome(int Reminded, int Sent, int NotWanted, int Failed)
{
    public static RunNotificationsOutcome Nothing { get; } = new(0, 0, 0, 0);
}
