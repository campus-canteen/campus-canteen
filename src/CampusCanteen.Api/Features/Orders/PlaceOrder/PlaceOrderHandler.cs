using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Orders.Shared;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

/// <summary>
/// UC-04: validates the request, then checks the cutoff (R1), one active order per student (R11), the dishes and each
/// dish's share (R29), lets the menu reserve stock (R4) and book the slot (R3), and saves once. A lost race (R5) is retried once (D1). A sold-out
/// dish is recorded as demand turned away (R19, D47). The student's cart for the day goes in the same save (D60), so a
/// refused order keeps it.
/// </summary>
public sealed class PlaceOrderHandler(
    IOrderRepository orders,
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems,
    ICartRepository carts,
    IUnitOfWork unitOfWork,
    ISoldOutLog soldOutLog,
    CanteenClock clock,
    IOptions<CanteenOptions> options) : ICommandHandler<PlaceOrderCommand, PlaceOrderResponse>
{
    public async Task<Result<PlaceOrderResponse>> HandleAsync(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = Order.CanPlace(command.StudentId, command.MenuDate, command.Lines);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var result = await TryPlaceOrderAsync(command, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        // The tracked menu is stale after a lost race: forget it and run the whole flow once more from the clock check.
        unitOfWork.Reset();
        return await TryPlaceOrderAsync(command, cancellationToken);
    }

    private async Task<Result<PlaceOrderResponse>> TryPlaceOrderAsync(PlaceOrderCommand command, CancellationToken cancellationToken)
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

        if (await orders.HasActiveOrderAsync(command.StudentId, command.MenuDate, cancellationToken))
        {
            return OrderErrors.AlreadyExists;
        }

        List<Guid> ids = [.. command.Lines.Select(line => line.MenuItemId)];
        var dishes = OrderedDishes.Check(ids, await menuItems.GetByIdsAsync(ids, cancellationToken));
        if (dishes.IsFailure)
        {
            return dishes.Error;
        }

        var share = menu.Value.CheckShare(command.Lines.Select(line => (line.MenuItemId, line.Quantity)), options.Value.MaxShareOfDishPercent);
        if (share.IsFailure)
        {
            return share.Error;
        }

        return await ReserveAndCommitAsync(menu.Value, command, cancellationToken);
    }

    private async Task<Result<PlaceOrderResponse>> ReserveAndCommitAsync(
        DailyMenu menu,
        PlaceOrderCommand command,
        CancellationToken cancellationToken)
    {
        var reserved = await ReservePortionsAsync(menu, command, cancellationToken);
        if (reserved.IsFailure)
        {
            return reserved.Error;
        }

        var booked = menu.BookSlot(command.PickupStart);
        if (booked.IsFailure)
        {
            return booked.Error;
        }

        // CanPlace accepted the request and the clock always gives a UTC instant, so Place cannot fail here.
        var window = menu.Slots.First(slot => slot.Window.Start == command.PickupStart).Window;
        var order = Order.Place(command.StudentId, command.MenuDate, window, clock.UtcNow, command.Lines).Value;

        var added = await orders.AddAsync(order, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error;
        }

        // D60: the day's cart has become this order.
        await carts.RemoveAsync(command.StudentId, command.MenuDate, cancellationToken);

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? PlaceOrderResponse.From(order) : saved.Error;
    }

    /// <summary>
    /// The menu refuses a dish that is not on it or sold out (R4). A refusal part-way leaves earlier reservations on the
    /// tracked menu, but nothing is saved: the request's unit of work ends with it. A sold-out dish is recorded as demand
    /// turned away (R19), outside the unit of work, before the refusal is returned.
    /// </summary>
    private async Task<Result> ReservePortionsAsync(DailyMenu menu, PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        foreach (var line in command.Lines)
        {
            var reserved = menu.ReservePortions(line.MenuItemId, line.Quantity);
            if (reserved.IsFailure)
            {
                if (reserved.Error.Code == DailyMenuErrors.SoldOutCode)
                {
                    var refusal = new SoldOutRefusal(command.MenuDate, line.MenuItemId, command.StudentId, line.Quantity, clock.UtcNow);
                    await soldOutLog.RecordAsync(refusal, cancellationToken);
                }

                return reserved.Error;
            }
        }

        return Result.Success();
    }
}
