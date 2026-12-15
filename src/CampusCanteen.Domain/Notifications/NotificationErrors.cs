namespace CampusCanteen.Domain.Notifications;

public static class NotificationErrors
{
    public static Error UnknownKind(string? name) => Error.Validation(
        "Notification.UnknownKind", $"'{name}' is not a kind of notification.");

    public static Error InvalidPage => Error.Validation("Notification.InvalidPage", "The page must be 1 or more.");

    public static Error ReadTargetRequired => Error.Validation(
        "Notification.ReadTargetRequired", "Say which notifications are read: some ids, or all.");
}
