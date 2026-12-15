using CampusCanteen.Domain.Notifications;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>The student's notifications, newest first (D70): the two counts, then the page; 3 round trips.</summary>
public sealed class EfNotificationsReader(CampusCanteenDbContext context) : INotificationsReader
{
    public async Task<NotificationsPage> GetAsync(Guid accountId, int skip, int take, CancellationToken cancellationToken = default)
    {
        var mine = context.Notifications.AsNoTracking().Where(n => n.AccountId == accountId);

        var total = await mine.CountAsync(cancellationToken);
        var unread = await mine.CountAsync(n => n.ReadAtUtc == null, cancellationToken);
        var items = await mine
            .OrderByDescending(n => n.CreatedAtUtc)
            .ThenByDescending(n => n.Id)
            .Skip(skip)
            .Take(take)
            .Select(n => new NotificationRow(
                n.Id,
                n.Kind,
                n.CreatedAtUtc,
                n.ReadAtUtc,
                new NotificationDetails(n.MenuDate, n.MenuItemId, n.DishName, n.OrderId, n.Amount)))
            .ToListAsync(cancellationToken);

        return new NotificationsPage(items, total, unread);
    }
}
