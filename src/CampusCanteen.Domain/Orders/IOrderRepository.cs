namespace CampusCanteen.Domain.Orders;

/// <summary>Store of student orders. Expected failures use the shared Result contract.</summary>
public interface IOrderRepository
{
    /// <summary>Fails with <c>Order.NotFound</c> (404).</summary>
    Task<Result<Order>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Whether the student already has a non-cancelled order for the menu date (R11).</summary>
    Task<bool> HasActiveOrderAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the student has an order still to collect (R37): <c>Placed</c>, for <paramref name="today"/> or a later day.
    /// </summary>
    Task<bool> HasOrderToCollectAsync(Guid studentId, DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>Adds an order without saving it.</summary>
    Task<Result<Order>> AddAsync(Order order, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the tracked order, or <c>Order.NotFound</c> when it no longer exists. Saving fails with
    /// <c>Concurrency.Conflict</c> (409) when another request changed the order's status since it was read
    /// (its <c>Version</c>, D14), so two transitions of one order never both succeed.
    /// </summary>
    Task<Result<Order>> UpdateAsync(Order order, CancellationToken cancellationToken = default);
}
