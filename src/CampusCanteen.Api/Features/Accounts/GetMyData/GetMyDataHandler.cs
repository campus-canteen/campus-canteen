using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Waitlists;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Accounts.GetMyData;

/// <summary>
/// Download my data (D68): everything stored about the signed-in student, as one JSON file. The account (never its
/// password hash), every order with its lines, prices and the student's rating of each dish, the carts, and the wallet
/// with its whole ledger, the notifications and the waitlists (D70), and the starred dishes (R43). It reads through the readers the student's own pages
/// use, every row at once.
/// </summary>
public sealed class GetMyDataHandler(
    IAccountRepository accounts,
    IStudentOrdersReader orders,
    ICartRepository carts,
    IWalletHistoryReader wallets,
    INotificationsReader notifications,
    IWaitlistRepository waitlists,
    IFavouriteDishRepository favourites,
    IAccountSessionRepository sessions,
    CanteenClock clock) : IQueryHandler<GetMyDataQuery, GetMyDataResponse>
{
    public async Task<Result<GetMyDataResponse>> HandleAsync(GetMyDataQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        // The session check has just read this account; it is gone only if deleted in between (404).
        var account = await accounts.GetByIdAsync(query.StudentId, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        var data = new StudentData(
            account.Value,
            await orders.GetAsync(query.StudentId, null, null, 0, int.MaxValue, cancellationToken),
            await carts.GetForStudentAsync(query.StudentId, cancellationToken),
            await wallets.GetAsync(query.StudentId, 0, int.MaxValue, cancellationToken))
        {
            Notifications = await notifications.GetAsync(query.StudentId, 0, int.MaxValue, cancellationToken),
            Waitlist = await waitlists.GetForStudentAsync(query.StudentId, cancellationToken),
            Favourites = await favourites.GetForStudentAsync(query.StudentId, cancellationToken),
            Sessions = await sessions.GetForAccountAsync(query.StudentId, cancellationToken),
        };
        return GetMyDataResponse.From(data, clock.UtcNow, clock.Today);
    }
}

/// <summary>What the export gathers about one student, before it is written as JSON.</summary>
public sealed record StudentData(Account Account, StudentOrdersPage Orders, IReadOnlyList<Cart> Carts, WalletHistoryPage Wallet)
{
    /// <summary>Every notification, newest first (D70).</summary>
    public NotificationsPage Notifications { get; init; } = new([], 0, 0);

    /// <summary>Every waitlist entry (D70).</summary>
    public IReadOnlyList<WaitlistEntry> Waitlist { get; init; } = [];

    /// <summary>Every starred dish, newest first (R43).</summary>
    public IReadOnlyList<FavouriteDish> Favourites { get; init; } = [];

    /// <summary>Every session of the account, the last seen first (R44).</summary>
    public IReadOnlyList<AccountSession> Sessions { get; init; } = [];
}
