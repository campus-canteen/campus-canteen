using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Orders.Shared;
using CampusCanteen.Domain.Accounts;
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
/// refused order keeps it. Once the order is saved, the student is emailed a confirmation in the page's language (D63);
/// a send that fails (the sender has logged why) never changes the answer, and a refused order sends nothing.
/// </summary>
public sealed class PlaceOrderHandler(
    IOrderRepository orders,
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems,
    ICartRepository carts,
    IAccountRepository accounts,
    IEmailSender email,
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
        var items = await menuItems.GetByIdsAsync(ids, cancellationToken);
        var dishes = OrderedDishes.Check(ids, items);
        if (dishes.IsFailure)
        {
            return dishes.Error;
        }

        var share = menu.Value.CheckShare(command.Lines.Select(line => (line.MenuItemId, line.Quantity)), options.Value.MaxShareOfDishPercent);
        if (share.IsFailure)
        {
            return share.Error;
        }

        return await ReserveAndCommitAsync(menu.Value, command, items, cancellationToken);
    }

    private async Task<Result<PlaceOrderResponse>> ReserveAndCommitAsync(
        DailyMenu menu,
        PlaceOrderCommand command,
        IReadOnlyList<MenuItem> items,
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

        var saved = await AddAndSaveAsync(order, cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        // Not the request's token: a student who leaves the page now still gets the email (Sprint 7 review, finding 1).
        // Each sender's own timeout bounds the send.
        await SendConfirmationAsync(order, items, command.Language, CancellationToken.None);
        return PlaceOrderResponse.From(order);
    }

    /// <summary>The order added, the day's cart removed (D60: it has become this order), and one save.</summary>
    private async Task<Result> AddAndSaveAsync(Order order, CancellationToken cancellationToken)
    {
        var added = await orders.AddAsync(order, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error;
        }

        await carts.RemoveAsync(order.StudentId, order.MenuDate, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// D63: the order is saved, so whatever happens here the answer is the order. A send that fails is
    /// <c>Email.SendFailed</c>, logged by the sender; it is not returned. The student is the signed-in account (D42), so it
    /// is found; if it were not, nothing is sent. Called with no cancellation, since the order is already saved.
    /// </summary>
    private async Task SendConfirmationAsync(
        Order order, IReadOnlyList<MenuItem> items, string? language, CancellationToken cancellationToken)
    {
        var student = await accounts.GetByIdAsync(order.StudentId, cancellationToken);
        if (student.IsFailure)
        {
            return;
        }

        // OrderedDishes.Check found every dish of the order among these items.
        List<OrderConfirmationEmail.Dish> dishes =
        [
            .. order.Lines.Select(line =>
            {
                var item = items.First(candidate => candidate.Id == line.MenuItemId);
                return new OrderConfirmationEmail.Dish(item.Name, line.Quantity, item.Price.Amount);
            }),
        ];
        var message = OrderConfirmationEmail.Create(new OrderConfirmationEmail.Confirmation(
            student.Value.Email, student.Value.Name, order.MenuDate, order.Pickup.Start, order.Pickup.End, dishes,
            clock.OrderCutoffLocal, language));
        _ = await email.SendAsync(message, cancellationToken);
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
