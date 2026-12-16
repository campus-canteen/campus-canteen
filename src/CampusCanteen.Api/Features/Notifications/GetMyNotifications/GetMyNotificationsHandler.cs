using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Notifications.GetMyNotifications;

/// <summary>D70: one page of the signed-in student's notifications, newest first, and the unread count. None is an empty page.</summary>
public sealed class GetMyNotificationsHandler(INotificationsReader notifications, IOptions<CanteenOptions> options)
    : IQueryHandler<GetMyNotificationsQuery, GetMyNotificationsResponse>
{
    private readonly int _pageSize = options.Value.NotificationsPageSize;

    public async Task<Result<GetMyNotificationsResponse>> HandleAsync(GetMyNotificationsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < 1)
        {
            return NotificationErrors.InvalidPage;
        }

        var page = await notifications.GetAsync(query.StudentId, (query.Page - 1) * _pageSize, _pageSize, cancellationToken);
        return GetMyNotificationsResponse.From(page, query.Page, _pageSize);
    }
}
