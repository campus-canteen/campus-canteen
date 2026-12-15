using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="INotificationRepository"/> (D70). Adds and removals take effect at once; the notifications are
/// live instances, so a mark read shows at once.
/// </summary>
public sealed class FakeNotificationRepository(params Notification[] notifications) : INotificationRepository
{
    private readonly List<Notification> _notifications = [.. notifications];

    public IReadOnlyList<Notification> Notifications => _notifications;

    /// <summary>Drops every notification, as a <c>Reset</c> drops what a failed attempt added (for <c>FakeUnitOfWork.OnReset</c>).</summary>
    public void Clear() => _notifications.Clear();

    public Task AddAsync(IEnumerable<Notification> notifications, CancellationToken cancellationToken = default)
    {
        _notifications.AddRange(notifications);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Notification>> GetUnreadAsync(
        Guid accountId, IReadOnlyCollection<Guid>? ids, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Notification>>(
            [.. _notifications.Where(n => n.AccountId == accountId && !n.IsRead && (ids is null || ids.Contains(n.Id)))]);

    /// <summary>The students <see cref="GetStudentsToRemindAsync"/> answers for each day: the fake does not read carts or orders.</summary>
    public Dictionary<DateOnly, List<Guid>> ToRemind { get; } = [];

    public Task<IReadOnlyList<Notification>> GetPendingEmailsAsync(int take, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Notification>>(
            [.. _notifications.Where(n => n.EmailState == NotificationEmailState.Pending).OrderBy(n => n.CreatedAtUtc).Take(take)]);

    public Task<IReadOnlyList<Guid>> GetStudentsToRemindAsync(DateOnly menuDate, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Guid>>(ToRemind.TryGetValue(menuDate, out var students) ? [.. students] : []);

    public Task RemoveForOrderAsync(Guid orderId, NotificationKind kind, CancellationToken cancellationToken = default)
    {
        _notifications.RemoveAll(n => n.OrderId == orderId && n.Kind == kind);
        return Task.CompletedTask;
    }
}
