using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Features.Notifications.MarkNotificationsRead;

/// <summary>
/// D70: the signed-in student marks notifications read: the ids given, or every unread one with <c>all</c>. One of the
/// two is required. An id that is not the student's, or already read, is passed over: the answer is the same, so it
/// tells nobody which ids exist (as R16's 404, without failing a whole batch over one stale id).
/// </summary>
public sealed class MarkNotificationsReadHandler(
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<MarkNotificationsReadCommand>
{
    public async Task<Result> HandleAsync(MarkNotificationsReadCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!command.All && (command.Ids is null || command.Ids.Count == 0))
        {
            return NotificationErrors.ReadTargetRequired;
        }

        var unread = await notifications.GetUnreadAsync(command.StudentId, command.All ? null : command.Ids, cancellationToken);
        if (unread.Count == 0)
        {
            return Result.Success();
        }

        var now = clock.UtcNow;
        foreach (var notification in unread)
        {
            notification.MarkRead(now);
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
