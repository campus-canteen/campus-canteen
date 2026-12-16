using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Waitlists.Shared;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Orders.CancelOrder;

/// <summary>
/// UC-05: the signed-in student cancels their own order before the cutoff (R2); the portions and the slot place go back
/// (R8), and a <c>Wallet</c> order's whole charge goes back to the wallet in the same save (D66). A dish that was sold out
/// and has portions again tells the students waiting for it, in the same save (D70).
/// </summary>
public sealed class CancelOrderHandler(
    IOrderRepository orders,
    IDailyMenuRepository dailyMenus,
    IWalletRepository wallets,
    WaitlistNotifier waitlist,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<CancelOrderCommand>
{
    public async Task<Result> HandleAsync(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var order = await LoadOwnOrderAsync(command, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        var menu = await dailyMenus.GetByDateAsync(order.Value.MenuDate, cancellationToken);
        if (menu.IsFailure)
        {
            return menu.Error;
        }

        var wallet = await LoadPayingWalletAsync(order.Value, cancellationToken);
        if (wallet.IsFailure)
        {
            return wallet.Error;
        }

        var now = clock.UtcNow;
        var cancelled = order.Value.Cancel(now, clock.CutoffUtc(order.Value.MenuDate));
        if (cancelled.IsFailure)
        {
            return cancelled.Error;
        }

        var soldOut = WaitlistNotifier.SoldOut(menu.Value);
        var released = ReleaseToMenu(menu.Value, order.Value);
        if (released.IsFailure)
        {
            return released;
        }

        await waitlist.NotifyDishesBackAsync(menu.Value, soldOut, now, cancellationToken);
        return await SaveAsync(order.Value, wallet.Value.Refunded(order.Value.Id, now), cancellationToken);
    }

    /// <summary>
    /// D66: the wallet that paid for the order, read before anything changes; none for an <c>AtCounter</c> order. A
    /// <c>Wallet</c> order's student always has one (the charge made it hold money), so a missing one is returned as is.
    /// </summary>
    private async Task<Result<PayingWallet>> LoadPayingWalletAsync(Order order, CancellationToken cancellationToken)
    {
        if (order.Payment != OrderPayment.Wallet)
        {
            return new PayingWallet(null);
        }

        var wallet = await wallets.GetByStudentIdAsync(order.StudentId, cancellationToken);
        return wallet.IsFailure ? wallet.Error : new PayingWallet(wallet.Value);
    }

    /// <summary>
    /// D42: a student cancels only their own order. Another student's order answers as if it did not exist, so the answer
    /// does not tell anyone which order ids are real.
    /// </summary>
    private async Task<Result<Order>> LoadOwnOrderAsync(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(command.Id, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        return order.Value.StudentId == command.StudentId ? order.Value : OrderErrors.NotFound(command.Id);
    }

    /// <summary>R8: the portions and the slot place go back to the menu.</summary>
    private static Result ReleaseToMenu(DailyMenu menu, Order order)
    {
        foreach (var line in order.Lines)
        {
            var released = menu.ReleasePortions(line.MenuItemId, line.Quantity);
            if (released.IsFailure)
            {
                return released.Error;
            }
        }

        return menu.ReleaseSlot(order.Pickup.Start);
    }

    private async Task<Result> SaveAsync(Order order, Wallet? wallet, CancellationToken cancellationToken)
    {
        var updated = await orders.UpdateAsync(order, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        if (wallet is not null)
        {
            var refunded = await wallets.UpdateAsync(wallet, cancellationToken);
            if (refunded.IsFailure)
            {
                return refunded.Error;
            }
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The wallet that paid for the order, or none at the counter.</summary>
    private sealed record PayingWallet(Wallet? Wallet)
    {
        /// <summary>The wallet with the order's whole charge given back (D66), or <c>null</c> at the counter.</summary>
        public Wallet? Refunded(Guid orderId, DateTime nowUtc)
        {
            Wallet?.RefundAll(orderId, nowUtc);
            return Wallet;
        }
    }
}
