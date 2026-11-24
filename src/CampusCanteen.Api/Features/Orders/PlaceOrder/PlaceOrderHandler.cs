using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

/// <summary>
/// UC-04: validates the request, then checks the cutoff (R1), one active order per student (R11) and the dishes, lets
/// the menu reserve stock (R4) and book the slot (R3), and saves once. A lost race (R5) is retried once (D1). A sold-out
/// dish is recorded as demand turned away (R19, D47).
/// </summary>
public sealed class PlaceOrderHandler(
    IOrderRepository orders,
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems,
    IUnitOfWork unitOfWork,
    ISoldOutLog soldOutLog,
    CanteenClock clock) : ICommandHandler<PlaceOrderCommand, PlaceOrderResponse>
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

        var items = await menuItems.GetByIdsAsync([.. command.Lines.Select(line => line.MenuItemId)], cancellationToken);
        var dishes = CheckDishes(command.Lines, items);
        if (dishes.IsFailure)
        {
            return dishes.Error;
        }

        return await ReserveAndCommitAsync(menu.Value, command, cancellationToken);
    }

    /// <summary>Every ordered dish exists and is active; whether it is on the day's menu is the menu's own check.</summary>
    private static Result CheckDishes(IReadOnlyList<NewOrderLine> lines, IReadOnlyList<MenuItem> items)
    {
        foreach (var line in lines)
        {
            var item = items.FirstOrDefault(candidate => candidate.Id == line.MenuItemId);
            if (item is null)
            {
                return DailyMenuErrors.UnknownMenuItem(line.MenuItemId);
            }

            if (!item.IsActive)
            {
                return MenuItemErrors.Inactive(item.Id);
            }
        }

        return Result.Success();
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
