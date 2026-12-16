using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Domain.Accounts;

/// <summary>What a profile change asks for (R36, D68; the email choices D70); <c>null</c> keeps the account's own value.</summary>
public sealed record ProfileChange(string? Name, string? Language, Allergens? HiddenAllergens, NotificationKind? EmailNotifications = null);
