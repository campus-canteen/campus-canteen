using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.GetDayOrders;

/// <summary>The day's orders at the counter, in the reader's order (pickup start, then the student's name).</summary>
public sealed record GetDayOrdersResponse(DateOnly Date, IReadOnlyList<GetDayOrdersResponseItem> Items)
{
    public static GetDayOrdersResponse From(DateOnly date, IReadOnlyList<DayOrderRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return new(date, rows.Select(GetDayOrdersResponseItem.From).ToArray());
    }
}

public sealed record GetDayOrdersResponseItem(
    Guid Id,
    string? StudentName,
    TimeOnly PickupStart,
    TimeOnly PickupEnd,
    string Status,
    IReadOnlyList<GetDayOrdersLineResponse> Lines)
{
    public static GetDayOrdersResponseItem From(DayOrderRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new(
            row.Id,
            row.StudentName,
            row.PickupStart,
            row.PickupEnd,
            row.Status.ToString(),
            row.Lines.Select(line => new GetDayOrdersLineResponse(line.MenuItemId, line.MenuItemName, line.Quantity)).ToArray());
    }
}

public sealed record GetDayOrdersLineResponse(Guid MenuItemId, string? Name, int Quantity);
