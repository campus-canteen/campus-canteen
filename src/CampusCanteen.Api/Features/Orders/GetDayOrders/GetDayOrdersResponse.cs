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

/// <summary>
/// One order at the counter; <paramref name="Payment"/> (<c>Wallet</c> or <c>AtCounter</c>) and <paramref name="Total"/>,
/// the sum of its lines at their own prices, tell the counter what to take at pickup (R32).
/// </summary>
public sealed record GetDayOrdersResponseItem(
    Guid Id,
    string? StudentName,
    TimeOnly PickupStart,
    TimeOnly PickupEnd,
    string Status,
    IReadOnlyList<GetDayOrdersLineResponse> Lines,
    string Payment,
    decimal Total)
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
            row.Lines.Select(line => new GetDayOrdersLineResponse(line.MenuItemId, line.MenuItemName, line.Quantity, line.UnitPrice)).ToArray(),
            row.Payment.ToString(),
            row.Lines.Sum(line => line.Quantity * line.UnitPrice));
    }
}

public sealed record GetDayOrdersLineResponse(Guid MenuItemId, string? Name, int Quantity, decimal UnitPrice);
