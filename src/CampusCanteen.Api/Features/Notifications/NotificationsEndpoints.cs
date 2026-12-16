using CampusCanteen.Api.Features.Notifications.GetMyNotifications;
using CampusCanteen.Api.Features.Notifications.MarkNotificationsRead;

namespace CampusCanteen.Api.Features.Notifications;

public static class NotificationsEndpoints
{
    /// <summary>The signed-in student's notifications (D70): <c>/me/notifications</c>, the student taken from the cookie.</summary>
    public static IEndpointRouteBuilder MapNotificationsEndpoints(this IEndpointRouteBuilder app)
    {
        var meGroup = app.MapGroup("/me").WithTags("Notifications");
        GetMyNotificationsEndpoint.Map(meGroup);
        MarkNotificationsReadEndpoint.Map(meGroup);
        return app;
    }
}
