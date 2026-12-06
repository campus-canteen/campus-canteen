using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Carts.SaveCart;

/// <summary>
/// UC-26: the signed-in student saves a day's whole cart (D60). The request's shape first (400), then R28 against the
/// day's menu and the clock: orders still open (R1), the menu published, each dish on it and within its share (R29), the
/// window one of its slots.
/// Nothing is reserved or booked (R3, R4 are the order's). An empty cart (no lines, no window) deletes the day's cart
/// and needs no menu. Every save also removes the student's carts for days before today. Two first saves at once clash
/// on the (student, date) index; the loser runs once more and replaces the winner's cart, so the last save wins.
/// </summary>
public sealed class SaveCartHandler(
    ICartRepository carts,
    IDailyMenuRepository dailyMenus,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    IOptions<CanteenOptions> options) : ICommandHandler<SaveCartCommand>
{
    public async Task<Result> HandleAsync(SaveCartCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = Cart.CanSave(command.StudentId, command.MenuDate, command.Lines);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var result = await TrySaveAsync(command, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        // A racing save of the same cart got there first: forget what is tracked and run once more on fresh rows.
        unitOfWork.Reset();
        return await TrySaveAsync(command, cancellationToken);
    }

    private async Task<Result> TrySaveAsync(SaveCartCommand command, CancellationToken cancellationToken)
    {
        var empty = Cart.IsEmpty(command.PickupStart, command.Lines);
        if (!empty)
        {
            var open = await CheckMenuAsync(command, cancellationToken);
            if (open.IsFailure)
            {
                return open.Error;
            }
        }

        await carts.RemoveBeforeAsync(command.StudentId, clock.Today, cancellationToken);
        var stored = empty ? await RemoveAsync(command, cancellationToken) : await StoreAsync(command, cancellationToken);
        return stored.IsFailure ? stored.Error : await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// R28: the day's orders are open (R1), its menu is published and has each dish, within its share (R29), and the
    /// chosen window.
    /// </summary>
    private async Task<Result> CheckMenuAsync(SaveCartCommand command, CancellationToken cancellationToken)
    {
        if (clock.IsPastCutoff(command.MenuDate))
        {
            return OrderErrors.OrdersClosed;
        }

        var menu = await dailyMenus.GetByDateAsync(command.MenuDate, cancellationToken);
        if (menu.IsFailure)
        {
            return menu.Error;
        }

        var missing = command.Lines.FirstOrDefault(line => !menu.Value.Entries.Any(entry => entry.MenuItemId == line.MenuItemId));
        if (missing is not null)
        {
            return DailyMenuErrors.ItemNotOnMenu(missing.MenuItemId);
        }

        var share = menu.Value.CheckShare(command.Lines.Select(line => (line.MenuItemId, line.Quantity)), options.Value.MaxShareOfDishPercent);
        if (share.IsFailure)
        {
            return share;
        }

        return command.PickupStart is { } start && !menu.Value.Slots.Any(slot => slot.Window.Start == start)
            ? DailyMenuErrors.SlotNotFound
            : Result.Success();
    }

    private async Task<Result> RemoveAsync(SaveCartCommand command, CancellationToken cancellationToken)
    {
        await carts.RemoveAsync(command.StudentId, command.MenuDate, cancellationToken);
        return Result.Success();
    }

    private async Task<Result> StoreAsync(SaveCartCommand command, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var existing = await carts.GetAsync(command.StudentId, command.MenuDate, cancellationToken);
        if (existing.IsFailure)
        {
            // CanSave accepted the request and the clock always gives a UTC instant, so Create cannot fail here.
            var cart = Cart.Create(command.StudentId, command.MenuDate, command.PickupStart, command.Lines, now).Value;
            var added = await carts.AddAsync(cart, cancellationToken);
            return added.IsFailure ? added.Error : Result.Success();
        }

        // Same reason: the lines passed CanSave and the instant is UTC, so Replace cannot fail.
        _ = existing.Value.Replace(command.Lines, command.PickupStart, now);
        var updated = await carts.UpdateAsync(existing.Value, cancellationToken);
        return updated.IsFailure ? updated.Error : Result.Success();
    }
}
