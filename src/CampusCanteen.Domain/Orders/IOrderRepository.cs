namespace CampusCanteen.Domain.Orders;

/// <summary>Store of student orders. Expected failures use the shared Result contract.</summary>
public interface IOrderRepository
{
    /// <summary>Whether the student already has a non-cancelled order for the menu date (R11).</summary>
    Task<bool> HasActiveOrderAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default);

    /// <summary>Adds an order without saving it.</summary>
    Task<Result<Order>> AddAsync(Order order, CancellationToken cancellationToken = default);
}
