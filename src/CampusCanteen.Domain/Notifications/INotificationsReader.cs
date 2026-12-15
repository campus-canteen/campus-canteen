namespace CampusCanteen.Domain.Notifications;

/// <summary>The student's notifications, newest first, a page at a time (D70): the query side, untracked.</summary>
public interface INotificationsReader
{
    /// <summary>
    /// One page of the account's notifications, newest first (the same instant by id), with how many there are and how
    /// many are unread. No notification is an empty page, never a failure.
    /// </summary>
    Task<NotificationsPage> GetAsync(Guid accountId, int skip, int take, CancellationToken cancellationToken = default);
}

/// <summary>One page of notifications and the account's counts.</summary>
public sealed record NotificationsPage(IReadOnlyList<NotificationRow> Items, int Total, int Unread);

/// <summary>A notification as the centre lists it.</summary>
public sealed record NotificationRow(
    Guid Id,
    NotificationKind Kind,
    DateTime CreatedAtUtc,
    DateTime? ReadAtUtc,
    NotificationDetails Details);

/// <summary>The values a kind's text needs (as <see cref="Notification"/>'s); the others are <c>null</c>.</summary>
public sealed record NotificationDetails(DateOnly? MenuDate, Guid? MenuItemId, string? DishName, Guid? OrderId, decimal? Amount);
