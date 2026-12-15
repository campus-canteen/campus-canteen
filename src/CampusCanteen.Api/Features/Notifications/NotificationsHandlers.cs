using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Notifications.GetMyNotifications;
using CampusCanteen.Api.Features.Notifications.MarkNotificationsRead;
using CampusCanteen.Api.Features.Notifications.RunNotifications;

namespace CampusCanteen.Api.Features.Notifications;

public static class NotificationsHandlers
{
    public static IServiceCollection AddNotificationsHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetMyNotificationsQuery, GetMyNotificationsResponse>, GetMyNotificationsHandler>();
        services.AddScoped<ICommandHandler<MarkNotificationsReadCommand>, MarkNotificationsReadHandler>();

        // D70: run by the background service (Common/Notifications/NotificationDispatcher), never by a route.
        services.AddScoped<ICommandHandler<RunNotificationsCommand, RunNotificationsOutcome>, RunNotificationsHandler>();
        return services;
    }
}
