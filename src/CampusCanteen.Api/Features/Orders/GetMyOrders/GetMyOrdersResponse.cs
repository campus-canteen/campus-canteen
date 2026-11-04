using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.GetMyOrders;

/// <summary>One page of a student's orders; <paramref name="TotalCount"/> counts every order that matches the filter.</summary>
public sealed record GetMyOrdersResponse(IReadOnlyList<GetMyOrdersResponseItem> Items, int Page, int PageSize, int TotalCount)
{
    public static GetMyOrdersResponse From(StudentOrdersPage page, int pageNumber, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(page);
        return new(page.Orders.Select(GetMyOrdersResponseItem.From).ToArray(), pageNumber, pageSize, page.TotalCount);
    }
}

public sealed record GetMyOrdersResponseItem(
    Guid Id,
    DateOnly MenuDate,
    TimeOnly PickupStart,
    TimeOnly PickupEnd,
    string Status,
    DateTime PlacedAtUtc,
    IReadOnlyList<GetMyOrdersLineResponse> Lines)
{
    public static GetMyOrdersResponseItem From(StudentOrderRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new(
            row.Id,
            row.MenuDate,
            row.PickupStart,
            row.PickupEnd,
            row.Status.ToString(),
            row.PlacedAtUtc,
            row.Lines.Select(line => new GetMyOrdersLineResponse(line.MenuItemId, line.MenuItemName, line.Quantity)).ToArray());
    }
}

public sealed record GetMyOrdersLineResponse(Guid MenuItemId, string? Name, int Quantity);
