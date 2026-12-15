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

    /// <summary>The notifications whose email is still pending, tracked, oldest first, at most <paramref name="take"/> (D70).</summary>
    Task<IReadOnlyList<Notification>> GetPendingEmailsAsync(int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// R42: the active students to remind of <paramref name="menuDate"/>'s cutoff: a cart for that day holding at least one
    /// dish, no active (not cancelled) order that day, and no reminder for that day yet. None is an empty list.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetStudentsToRemindAsync(DateOnly menuDate, CancellationToken cancellationToken = default);

    /// <summary>Marks the order's notifications of <paramref name="kind"/> to be removed, if there are any; never fails.</summary>
    Task RemoveForOrderAsync(Guid orderId, NotificationKind kind, CancellationToken cancellationToken = default);
}
