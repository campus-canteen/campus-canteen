using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Ratings;

namespace CampusCanteen.Api.Features.Orders.GetMyOrders;

/// <summary>One page of a student's orders; <paramref name="TotalCount"/> counts every order that matches the filter.</summary>
public sealed record GetMyOrdersResponse(IReadOnlyList<GetMyOrdersResponseItem> Items, int Page, int PageSize, int TotalCount)
{
    public static GetMyOrdersResponse From(StudentOrdersPage page, int pageNumber, int pageSize, DateOnly todayLocal)
    {
        ArgumentNullException.ThrowIfNull(page);
        return new(
            page.Orders.Select(row => GetMyOrdersResponseItem.From(row, todayLocal)).ToArray(),
            pageNumber,
            pageSize,
            page.TotalCount);
    }
}

/// <summary>
/// One order; <paramref name="CanRate"/> says whether its dishes can be rated today (R31); <paramref name="Payment"/>
/// (<c>Wallet</c> or <c>AtCounter</c>) and <paramref name="Total"/>, the sum of its lines at their own prices (R32).
/// </summary>
public sealed record GetMyOrdersResponseItem(
    Guid Id,
    DateOnly MenuDate,
    TimeOnly PickupStart,
    TimeOnly PickupEnd,
    string Status,
    DateTime PlacedAtUtc,
    bool CanRate,
    IReadOnlyList<GetMyOrdersLineResponse> Lines,
    string Payment,
    decimal Total)
{
    public static GetMyOrdersResponseItem From(StudentOrderRow row, DateOnly todayLocal)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new(
            row.Id,
            row.MenuDate,
            row.PickupStart,
            row.PickupEnd,
            row.Status.ToString(),
            row.PlacedAtUtc,
            DishRating.IsOpen(row.Status, row.MenuDate, todayLocal),
            row.Lines.Select(line => new GetMyOrdersLineResponse(line.MenuItemId, line.MenuItemName, line.Quantity, line.Liked, line.UnitPrice)).ToArray(),
            row.Payment.ToString(),
            row.Lines.Sum(line => line.Quantity * line.UnitPrice));
    }
}

/// <summary>
/// One dish; <paramref name="Liked"/> is the student's rating (R31): <c>true</c> up, <c>false</c> down, <c>null</c> none;
/// <paramref name="UnitPrice"/> the line's own price (R32).
/// </summary>
public sealed record GetMyOrdersLineResponse(Guid MenuItemId, string? Name, int Quantity, bool? Liked, decimal UnitPrice);
