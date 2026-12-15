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

    public Task RemoveForOrderAsync(Guid orderId, NotificationKind kind, CancellationToken cancellationToken = default)
    {
        _notifications.RemoveAll(n => n.OrderId == orderId && n.Kind == kind);
        return Task.CompletedTask;
    }
}
