using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public sealed class PlaceOrderHandler(
    IOrderRepository orders,
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    TimeProvider timeProvider) : ICommandHandler<PlaceOrderCommand, PlaceOrderResponse>
{
    public async Task<Result<PlaceOrderResponse>> HandleAsync(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var result = await TryPlaceOrderAsync(command, cancellationToken);
            if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
            {
                return result;
            }

            unitOfWork.Reset();
        }

        return ConcurrencyErrors.Conflict;
    }

    private async Task<Result<PlaceOrderResponse>> TryPlaceOrderAsync(
        PlaceOrderCommand command,
        CancellationToken cancellationToken)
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

        var items = await menuItems.GetByIdsAsync(command.Lines.Select(line => line.MenuItemId).ToArray(), cancellationToken);
        var availability = ValidateAvailability(menu.Value, command.PickupStart, command.Lines, items);
        if (availability.IsFailure)
        {
            return availability.Error;
        }

        return await CreateAndCommitAsync(menu.Value, command, cancellationToken);
    }

    private static Result ValidateAvailability(
        DailyMenu menu,
        TimeOnly pickupStart,
        IReadOnlyList<NewOrderLine> lines,
        IReadOnlyList<MenuItem> items)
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

            var entry = menu.Entries.FirstOrDefault(candidate => candidate.MenuItemId == line.MenuItemId);
            if (entry is null)
            {
                return DailyMenuErrors.ItemNotOnMenu(line.MenuItemId);
            }

            if (entry.PortionsLeft < line.Quantity)
            {
                return DailyMenuErrors.SoldOut(line.MenuItemId);
            }
        }

        var slot = menu.Slots.FirstOrDefault(candidate => candidate.Window.Start == pickupStart);
        if (slot is null)
        {
            return DailyMenuErrors.SlotNotFound;
        }

        return slot.Booked >= slot.Capacity ? DailyMenuErrors.SlotFull : Result.Success();
    }

    private async Task<Result<PlaceOrderResponse>> CreateAndCommitAsync(
        DailyMenu menu,
        PlaceOrderCommand command,
        CancellationToken cancellationToken)
    {
        var slot = menu.Slots.First(candidate => candidate.Window.Start == command.PickupStart);
        var order = Order.Place(
            command.StudentId,
            command.MenuDate,
            slot.Window,
            timeProvider.GetUtcNow().UtcDateTime,
            command.Lines);
        if (order.IsFailure)
        {
            return order.Error;
        }

        foreach (var line in command.Lines)
        {
            var reserved = menu.ReservePortions(line.MenuItemId, line.Quantity);
            if (reserved.IsFailure)
            {
                return reserved.Error;
            }
        }

        var booked = menu.BookSlot(command.PickupStart);
        if (booked.IsFailure)
        {
            return booked.Error;
        }
        var added = await orders.AddAsync(order.Value, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? PlaceOrderResponse.From(added.Value) : saved.Error;
    }
}
