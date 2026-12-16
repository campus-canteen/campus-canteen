namespace CampusCanteen.Api.Common.Notifications;

public static class NotificationSetup
{
    /// <summary>D70: the background service and its settings (<c>Notifications</c>), checked at start.</summary>
    public static IServiceCollection AddCanteenNotifications(this IServiceCollection services)
    {
        services.AddOptions<NotificationOptions>()
            .BindConfiguration(NotificationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddHostedService<NotificationDispatcher>();
        return services;
    }
}
