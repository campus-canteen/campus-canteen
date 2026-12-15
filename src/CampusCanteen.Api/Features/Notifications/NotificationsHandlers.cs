using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Notifications.GetMyNotifications;
using CampusCanteen.Api.Features.Notifications.MarkNotificationsRead;

namespace CampusCanteen.Api.Features.Notifications;

public static class NotificationsHandlers
{
    public static IServiceCollection AddNotificationsHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetMyNotificationsQuery, GetMyNotificationsResponse>, GetMyNotificationsHandler>();
        services.AddScoped<ICommandHandler<MarkNotificationsReadCommand>, MarkNotificationsReadHandler>();
        return services;
    }
}
