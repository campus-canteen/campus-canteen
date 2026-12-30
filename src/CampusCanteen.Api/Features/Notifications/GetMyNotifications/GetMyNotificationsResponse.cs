using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Features.Notifications.GetMyNotifications;

/// <summary>
/// One page of the student's notifications, newest first, with how many there are and how many are unread (the bell's
/// count, D70).
/// </summary>
public sealed record GetMyNotificationsResponse(
    IReadOnlyList<GetMyNotificationsItemResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int UnreadCount)
{
    public static GetMyNotificationsResponse From(NotificationsPage page, int pageNumber, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(page);
        return new(page.Items.Select(GetMyNotificationsItemResponse.From).ToArray(), pageNumber, pageSize, page.Total, page.Unread);
    }
}

/// <summary>
/// One notification: <paramref name="Kind"/> is <c>DishBack</c>, <c>CutoffReminder</c>, <c>TopUpCredited</c>, <c>CounterTopUp</c>, <c>CounterPayOut</c> or
/// <c>NoShowRecorded</c>, and only the values its text needs are set: the menu date (a dish back, a reminder, a
/// no-show), the dish and its name (a dish back), the order (a no-show), the amount (a top-up, or the charge a no-show
/// kept). The page writes the text in its own language.
/// </summary>
public sealed record GetMyNotificationsItemResponse(
    Guid Id,
    string Kind,
    DateTime CreatedAtUtc,
    bool IsRead,
    DateOnly? MenuDate,
    Guid? MenuItemId,
    string? DishName,
    Guid? OrderId,
    decimal? Amount)
{
    public static GetMyNotificationsItemResponse From(NotificationRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        var details = row.Details;
        return new(
            row.Id,
            row.Kind.ToString(),
            row.CreatedAtUtc,
            row.ReadAtUtc is not null,
            details.MenuDate,
            details.MenuItemId,
            details.DishName,
            details.OrderId,
            details.Amount);
    }
}
