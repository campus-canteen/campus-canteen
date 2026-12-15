using CampusCanteen.Domain.Notifications;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

public sealed class EfNotificationRepository(CampusCanteenDbContext context) : INotificationRepository
{
    public Task AddAsync(IEnumerable<Notification> notifications, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        context.Notifications.AddRange(notifications);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Notification>> GetUnreadAsync(
        Guid accountId, IReadOnlyCollection<Guid>? ids, CancellationToken cancellationToken = default)
    {
        var unread = context.Notifications.Where(n => n.AccountId == accountId && n.ReadAtUtc == null);
        if (ids is not null)
        {
            unread = unread.Where(n => ids.Contains(n.Id));
        }

        return await unread.ToListAsync(cancellationToken);
    }

    public async Task RemoveForOrderAsync(Guid orderId, NotificationKind kind, CancellationToken cancellationToken = default)
    {
        // Tracked and removed, not ExecuteDelete: the removal belongs to the caller's one save (README §8).
        var found = await context.Notifications.Where(n => n.OrderId == orderId && n.Kind == kind).ToListAsync(cancellationToken);
        context.Notifications.RemoveRange(found);
    }
}
