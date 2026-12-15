using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;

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

    public async Task<IReadOnlyList<Notification>> GetPendingEmailsAsync(int take, CancellationToken cancellationToken = default) =>
        await context.Notifications
            .Where(n => n.EmailState == NotificationEmailState.Pending)
            .OrderBy(n => n.CreatedAtUtc)
            .ThenBy(n => n.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetStudentsToRemindAsync(DateOnly menuDate, CancellationToken cancellationToken = default)
    {
        var students = context.Accounts.Where(a => a.Role == AccountRole.Student && a.IsActive).Select(a => a.Id);
        var ordered = context.Orders.Where(o => o.MenuDate == menuDate && o.Status != OrderStatus.Cancelled).Select(o => o.StudentId);
        var reminded = context.Notifications
            .Where(n => n.Kind == NotificationKind.CutoffReminder && n.MenuDate == menuDate)
            .Select(n => n.AccountId);

        var carts = await context.Carts.AsNoTracking()
            .Where(c => c.MenuDate == menuDate && students.Contains(c.StudentId) && !ordered.Contains(c.StudentId) && !reminded.Contains(c.StudentId))
            .ToListAsync(cancellationToken);

        // A cart may hold only a window (R28); its lines are one JSON column, so "at least one dish" is read here.
        return [.. carts.Where(c => c.Lines.Count > 0).Select(c => c.StudentId)];
    }

    public async Task RemoveForOrderAsync(Guid orderId, NotificationKind kind, CancellationToken cancellationToken = default)
    {
        // Tracked and removed, not ExecuteDelete: the removal belongs to the caller's one save (README §8).
        var found = await context.Notifications.Where(n => n.OrderId == orderId && n.Kind == kind).ToListAsync(cancellationToken);
        context.Notifications.RemoveRange(found);
    }
}
