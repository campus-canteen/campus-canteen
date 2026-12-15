namespace CampusCanteen.Domain.Notifications;

/// <summary>
/// Store of the students' notifications (D70). Same contract as every repository (D13). A notification is added in the
/// unit of work of the change it reports, so it is saved with it or not at all.
/// </summary>
public interface INotificationRepository
{
    /// <summary>Adds the notifications to be saved with the unit of work; none is nothing.</summary>
    Task AddAsync(IEnumerable<Notification> notifications, CancellationToken cancellationToken = default);

    /// <summary>
    /// The account's unread notifications, tracked: those of <paramref name="ids"/> (an id that is not the account's, or
    /// already read, is left out), or every unread one when <paramref name="ids"/> is <c>null</c>.
    /// </summary>
    Task<IReadOnlyList<Notification>> GetUnreadAsync(Guid accountId, IReadOnlyCollection<Guid>? ids, CancellationToken cancellationToken = default);

    /// <summary>Marks the order's notifications of <paramref name="kind"/> to be removed, if there are any; never fails.</summary>
    Task RemoveForOrderAsync(Guid orderId, NotificationKind kind, CancellationToken cancellationToken = default);
}
