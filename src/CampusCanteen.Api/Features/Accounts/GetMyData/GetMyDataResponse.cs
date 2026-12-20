using System.Text.Json;

using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Waitlists;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Accounts.GetMyData;

/// <summary>The export as a file (D68): its name and the data, written as indented camel-case JSON by <see cref="ToBytes"/>.</summary>
public sealed record GetMyDataResponse(string FileName, MyDataExport Data)
{
    public const string ContentType = "application/json";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static GetMyDataResponse From(StudentData data, DateTime exportedAtUtc, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(data);
        var account = data.Account;
        return new(
            $"campuscanteen-my-data-{today:yyyy-MM-dd}.json",
            new MyDataExport(
                exportedAtUtc,
                new MyDataAccount(
                    account.Id,
                    account.Email,
                    account.Name,
                    account.Role.ToString(),
                    account.IsActive,
                    account.PreferredLanguage,
                    AllergenList.Names(account.HiddenAllergens),
                    NotificationKindList.Names(account.EmailNotifications)),
                data.Orders.Orders.Select(MyDataOrder.From).ToArray(),
                data.Carts.Select(MyDataCart.From).ToArray(),
                new MyDataWallet(data.Wallet.Balance, data.Wallet.Entries.Select(MyDataWalletEntry.From).ToArray()))
            {
                Notifications = data.Notifications.Items.Select(MyDataNotification.From).ToArray(),
                Waitlist = data.Waitlist.Select(MyDataWaitlistEntry.From).ToArray(),
                Favourites = data.Favourites.Select(MyDataFavourite.From).ToArray(),
                Sessions = data.Sessions.Select(MyDataSession.From).ToArray(),
            });
    }

    public byte[] ToBytes() => JsonSerializer.SerializeToUtf8Bytes(Data, Json);
}

public sealed record MyDataExport(
    DateTime ExportedAtUtc,
    MyDataAccount Account,
    IReadOnlyList<MyDataOrder> Orders,
    IReadOnlyList<MyDataCart> Carts,
    MyDataWallet Wallet)
{
    /// <summary>Every notification, newest first (D70).</summary>
    public IReadOnlyList<MyDataNotification> Notifications { get; init; } = [];

    /// <summary>The dishes the student waits for (D70).</summary>
    public IReadOnlyList<MyDataWaitlistEntry> Waitlist { get; init; } = [];

    /// <summary>The starred dishes, newest first (R43).</summary>
    public IReadOnlyList<MyDataFavourite> Favourites { get; init; } = [];

    /// <summary>The account's sessions, the last seen first (R44).</summary>
    public IReadOnlyList<MyDataSession> Sessions { get; init; } = [];
}

public sealed record MyDataAccount(
    Guid Id,
    string Email,
    string Name,
    string Role,
    bool IsActive,
    string? Language,
    IReadOnlyList<string> HiddenAllergens,
    IReadOnlyList<string> EmailNotifications);

/// <summary>An order with its lines; each line's <c>Liked</c> is the student's rating of the dish (R31), <c>null</c> for none.</summary>
public sealed record MyDataOrder(
    Guid Id,
    DateOnly MenuDate,
    TimeOnly PickupStart,
    TimeOnly PickupEnd,
    string Status,
    string Payment,
    DateTime PlacedAtUtc,
    decimal Total,
    IReadOnlyList<MyDataOrderLine> Lines)
{
    public static MyDataOrder From(StudentOrderRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new(
            row.Id,
            row.MenuDate,
            row.PickupStart,
            row.PickupEnd,
            row.Status.ToString(),
            row.Payment.ToString(),
            row.PlacedAtUtc,
            row.Lines.Sum(line => line.UnitPrice * line.Quantity),
            row.Lines.Select(line => new MyDataOrderLine(line.MenuItemId, line.MenuItemName, line.Quantity, line.UnitPrice, line.Liked)).ToArray());
    }
}

public sealed record MyDataOrderLine(Guid MenuItemId, string? MenuItemName, int Quantity, decimal UnitPrice, bool? Liked);

public sealed record MyDataCart(DateOnly MenuDate, TimeOnly? PickupStart, DateTime UpdatedAtUtc, IReadOnlyList<MyDataCartLine> Lines)
{
    public static MyDataCart From(Cart cart)
    {
        ArgumentNullException.ThrowIfNull(cart);
        return new(
            cart.MenuDate,
            cart.PickupStart,
            cart.UpdatedAtUtc,
            cart.Lines.Select(line => new MyDataCartLine(line.MenuItemId, line.Quantity)).ToArray());
    }
}

public sealed record MyDataCartLine(Guid MenuItemId, int Quantity);

/// <summary>The balance and every ledger entry, newest first (D66); no wallet is a balance of 0 and no entries.</summary>
public sealed record MyDataWallet(decimal Balance, IReadOnlyList<MyDataWalletEntry> Entries);

public sealed record MyDataWalletEntry(Guid Id, string Kind, decimal Amount, DateTime CreatedAtUtc, Guid? OrderId, DateOnly? MenuDate, bool ByCard)
{
    public static MyDataWalletEntry From(WalletHistoryRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new(row.Id, row.Kind.ToString(), row.Amount, row.CreatedAtUtc, row.OrderId, row.MenuDate, row.ByCard);
    }
}

/// <summary>A notification (D70): its kind, when, whether read, and the values its text needs.</summary>
public sealed record MyDataNotification(Guid Id, string Kind, DateTime CreatedAtUtc, DateTime? ReadAtUtc, NotificationDetails Details)
{
    public static MyDataNotification From(NotificationRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new(row.Id, row.Kind.ToString(), row.CreatedAtUtc, row.ReadAtUtc, row.Details);
    }
}

/// <summary>A dish the student waits for on a day (D70).</summary>
public sealed record MyDataWaitlistEntry(DateOnly MenuDate, Guid MenuItemId, DateTime CreatedAtUtc)
{
    public static MyDataWaitlistEntry From(WaitlistEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new(entry.MenuDate, entry.MenuItemId, entry.CreatedAtUtc);
    }
}

/// <summary>A dish the student starred (R43).</summary>
public sealed record MyDataFavourite(Guid MenuItemId, DateTime StarredAtUtc)
{
    public static MyDataFavourite From(FavouriteDish favourite)
    {
        ArgumentNullException.ThrowIfNull(favourite);
        return new(favourite.MenuItemId, favourite.CreatedAtUtc);
    }
}

/// <summary>A sign-in of the account (R44): the device label, never more of the browser or its address.</summary>
public sealed record MyDataSession(string? Device, DateTime SignedInAtUtc, DateTime LastSeenAtUtc)
{
    public static MyDataSession From(AccountSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new(session.Device, session.SignedInAtUtc, session.LastSeenAtUtc);
    }
}
