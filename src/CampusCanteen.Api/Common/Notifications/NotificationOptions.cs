using System.ComponentModel.DataAnnotations;

namespace CampusCanteen.Api.Common.Notifications;

/// <summary>
/// The background service of D70 (<c>Notifications</c> in configuration): how often it runs, when the reminder goes out,
/// how many emails one run sends and how many times one is tried.
/// </summary>
public sealed class NotificationOptions
{
    public const string SectionName = "Notifications";

    /// <summary>Whether the background service runs at all; the integration tests turn it off and run it by hand.</summary>
    public bool DispatcherEnabled { get; init; } = true;

    /// <summary>Seconds between two runs.</summary>
    [Range(1, 3600)]
    public int TickSeconds { get; init; } = 30;

    /// <summary>R42: how long before the day's cutoff the reminder goes out.</summary>
    [Range(1, 600)]
    public int ReminderLeadMinutes { get; init; } = 30;

    /// <summary>At most this many emails per run, oldest first.</summary>
    [Range(1, 500)]
    public int EmailsPerTick { get; init; } = 20;

    /// <summary>A notification's email is given up after this many failed sends; the notification stays in the centre.</summary>
    [Range(1, 20)]
    public int MaxEmailAttempts { get; init; } = 3;
}
