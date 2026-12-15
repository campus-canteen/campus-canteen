using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Orders.Shared;
using CampusCanteen.Api.Features.Waitlists.Shared;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Orders.UpdateOrder;

/// <summary>
/// UC-20: the signed-in student changes their own placed order before the cutoff (R20): its dishes, quantities and
/// pickup window, never its date. The full new list keeps each dish's share (R29). Only what changes is checked and moved: the menu reserves what grows (R4) and
/// releases what shrinks, and the booking moves to the new window (R3). One save; a lost race is retried once (R5, D1).
/// The extra portions of a sold-out dish are recorded as demand turned away (R19). A kept dish keeps its price and a new
/// one takes its price now (D66); a <c>Wallet</c> order is charged or refunded the difference in the same save, and a
/// change the balance cannot pay for is refused before anything moves. A sold-out dish the change gives portions back
/// to tells the students waiting for it, in the same save (D70).
/// </summary>
public sealed class UpdateOrderHandler(
    IOrderRepository orders,
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems,
    IWalletRepository wallets,
    WaitlistNotifier waitlist,
    IUnitOfWork unitOfWork,
    ISoldOutLog soldOutLog,
    CanteenClock clock,
    IOptions<CanteenOptions> options) : ICommandHandler<UpdateOrderCommand, UpdateOrderResponse>
{
    public async Task<Result<UpdateOrderResponse>> HandleAsync(UpdateOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = Order.CanChange(command.Lines);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var result = await TryUpdateOrderAsync(command, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        // The tracked order and menu are stale after a lost race: forget them and run the whole flow once more.
        unitOfWork.Reset();
        return await TryUpdateOrderAsync(command, cancellationToken);
    }

    private async Task<Result<UpdateOrderResponse>> TryUpdateOrderAsync(UpdateOrderCommand command, CancellationToken cancellationToken)
    {
        // One instant for the whole attempt: the cutoff checked when the order loads is the one Change checks after the
        // reads, so the order and the menu always change together (Sprint 6 review, finding 1).
        var now = clock.UtcNow;
        var order = await LoadChangeableOrderAsync(command, now, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        var changes = DishChange.Between(order.Value.Lines, command.Lines);
        if (changes.Count == 0 && order.Value.Pickup.Start == command.PickupStart)
        {
            // Nothing changes, so nothing is checked or saved: the order as it is.
            return UpdateOrderResponse.From(order.Value);
        }

        var menu = await dailyMenus.GetByDateAsync(order.Value.MenuDate, cancellationToken);
        if (menu.IsFailure)
        {
            return menu.Error;
        }

        var lines = await CheckChangeAsync(menu.Value, command, changes, cancellationToken);
        if (lines.IsFailure)
        {
            return lines.Error;
        }

        var money = await CheckMoneyAsync(order.Value, lines.Value, cancellationToken);
        return money.IsFailure
            ? money.Error
            : await ApplyAndCommitAsync(new PlannedChange(order.Value, menu.Value, changes, lines.Value, money.Value), command, now, cancellationToken);
    }

    /// <summary>
    /// The dishes that grow exist and are active, and the full new list keeps R29: an order above the share from before
    /// the rule fits it once it changes (D61). Returns the new lines priced (D66): a new dish always grows, so its price
    /// is among the dishes read; a kept dish keeps the price on the order, so its line's own is never used.
    /// </summary>
    private async Task<Result<List<NewOrderLine>>> CheckChangeAsync(
        DailyMenu menu, UpdateOrderCommand command, IReadOnlyList<DishChange> changes, CancellationToken cancellationToken)
    {
        List<Guid> grown = [.. changes.Where(change => change.Delta > 0).Select(change => change.MenuItemId)];
        var items = await menuItems.GetByIdsAsync(grown, cancellationToken);
        var dishes = OrderedDishes.Check(grown, items);
        if (dishes.IsFailure)
        {
            return dishes.Error;
        }

        var share = menu.CheckShare(command.Lines.Select(line => (line.MenuItemId, line.Quantity)), options.Value.MaxShareOfDishPercent);
        return share.IsFailure
            ? share.Error
            : command.Lines.Select(line => line with { UnitPrice = items.FirstOrDefault(item => item.Id == line.MenuItemId)?.Price.Amount ?? 0m }).ToList();
    }

    /// <summary>
    /// D66: what the change costs a <c>Wallet</c> order. More is checked against the balance now, before the menu
    /// changes; less is refunded. An <c>AtCounter</c> order, or a change that costs the same, touches no wallet.
    /// </summary>
    private async Task<Result<MoneyChange>> CheckMoneyAsync(Order order, IReadOnlyList<NewOrderLine> lines, CancellationToken cancellationToken)
    {
        var delta = order.TotalAfter(lines) - order.Total;
        if (order.Payment != OrderPayment.Wallet || delta == 0)
        {
            return new MoneyChange(null, 0m);
        }

        var wallet = await wallets.GetByStudentIdAsync(order.StudentId, cancellationToken);
        if (wallet.IsFailure)
        {
            return wallet.Error;
        }

        var funded = delta > 0 ? wallet.Value.CanCharge(delta) : Result.Success();
        return funded.IsFailure ? funded.Error : new MoneyChange(wallet.Value, delta);
    }

    /// <summary>The student's own order (another student's answers as if it did not exist, D42), still changeable (R20).</summary>
    private async Task<Result<Order>> LoadChangeableOrderAsync(UpdateOrderCommand command, DateTime now, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(command.Id, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        if (order.Value.StudentId != command.StudentId)
        {
            return OrderErrors.NotFound(command.Id);
        }

        var changeable = order.Value.CanBeChanged(now, clock.CutoffUtc(order.Value.MenuDate));
        return changeable.IsFailure ? changeable.Error : order.Value;
    }

    private async Task<Result<UpdateOrderResponse>> ApplyAndCommitAsync(
        PlannedChange planned,
        UpdateOrderCommand command,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var (order, menu, changes, lines, money) = planned;
        var soldOut = WaitlistNotifier.SoldOut(menu);
        var moved = await MovePortionsAsync(menu, order, changes, cancellationToken);
        if (moved.IsFailure)
        {
            return moved.Error;
        }

        var window = MoveBooking(menu, order.Pickup, command.PickupStart);
        if (window.IsFailure)
        {
            return window.Error;
        }

        // CanChange accepted the lines and LoadChangeableOrderAsync the order at this same instant, so Change cannot fail
        // here. A second read of the clock could: past the cutoff, the menu would be saved changed and the order not.
        _ = order.Change(lines, window.Value, now, clock.CutoffUtc(order.MenuDate));
        var settled = await SettleAsync(order, money, now, cancellationToken);
        if (settled.IsFailure)
        {
            return settled.Error;
        }

        await waitlist.NotifyDishesBackAsync(menu, soldOut, now, cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? UpdateOrderResponse.From(order) : saved.Error;
    }

    /// <summary>
    /// Releases what shrinks, then reserves what grows (R4). A refusal part-way leaves earlier changes on the tracked
    /// menu, but nothing is saved: the request's unit of work ends with it. A sold-out dish is recorded with the extra
    /// portions asked for (R19), outside the unit of work, before the refusal is returned.
    /// </summary>
    private async Task<Result> MovePortionsAsync(DailyMenu menu, Order order, IReadOnlyList<DishChange> changes, CancellationToken cancellationToken)
    {
        foreach (var change in changes.OrderBy(change => change.Delta))
        {
            var moved = change.Delta < 0
                ? menu.ReleasePortions(change.MenuItemId, -change.Delta)
                : menu.ReservePortions(change.MenuItemId, change.Delta);
            if (moved.IsFailure)
            {
                if (moved.Error.Code == DailyMenuErrors.SoldOutCode)
                {
                    var refusal = new SoldOutRefusal(order.MenuDate, change.MenuItemId, order.StudentId, change.Delta, clock.UtcNow);
                    await soldOutLog.RecordAsync(refusal, cancellationToken);
                }

                return moved.Error;
            }
        }

        return Result.Success();
    }

    /// <summary>
    /// The order and its wallet marked to be saved together. CheckMoneyAsync checked the charge against this same
    /// difference, and a refund is part of what the order was charged, so neither can fail here.
    /// </summary>
    private async Task<Result> SettleAsync(Order order, MoneyChange money, DateTime now, CancellationToken cancellationToken)
    {
        var updated = await orders.UpdateAsync(order, cancellationToken);
        if (updated.IsFailure || money.Wallet is not { } wallet)
        {
            return updated;
        }

        _ = money.Delta > 0 ? wallet.Charge(order.Id, money.Delta, now) : wallet.Refund(order.Id, -money.Delta, now);
        return await wallets.UpdateAsync(wallet, cancellationToken);
    }

    /// <summary>The same window keeps its booking; a new one is booked first (R3), then the old one is released.</summary>
    private static Result<PickupWindow> MoveBooking(DailyMenu menu, PickupWindow current, TimeOnly start)
    {
        if (current.Start == start)
        {
            return current;
        }

        var booked = menu.BookSlot(start);
        if (booked.IsFailure)
        {
            return booked.Error;
        }

        var released = menu.ReleaseSlot(current.Start);
        return released.IsFailure ? released.Error : menu.Slots.First(slot => slot.Window.Start == start).Window;
    }

    /// <summary>How many portions of one dish the change adds (positive) or gives back (negative).</summary>
    private sealed record DishChange(Guid MenuItemId, int Delta)
    {
        /// <summary>One entry per dish whose quantity changes; a dish left out of <paramref name="requested"/> goes to zero.</summary>
        public static List<DishChange> Between(IReadOnlyList<OrderLine> current, IReadOnlyList<NewOrderLine> requested)
        {
            var deltas = requested.ToDictionary(line => line.MenuItemId, line => line.Quantity);
            foreach (var line in current)
            {
                deltas[line.MenuItemId] = deltas.GetValueOrDefault(line.MenuItemId) - line.Quantity;
            }

            return [.. deltas.Where(pair => pair.Value != 0).Select(pair => new DishChange(pair.Key, pair.Value))];
        }
    }

    /// <summary>
    /// What one change of an order moves: the order, its day's menu, each dish whose quantity changes, the new lines
    /// priced and the money.
    /// </summary>
    private sealed record PlannedChange(
        Order Order, DailyMenu Menu, IReadOnlyList<DishChange> Changes, IReadOnlyList<NewOrderLine> Lines, MoneyChange Money);

    /// <summary>The wallet a change charges (a positive delta) or refunds (a negative one); <c>null</c> when none moves.</summary>
    private sealed record MoneyChange(Wallet? Wallet, decimal Delta);
}
