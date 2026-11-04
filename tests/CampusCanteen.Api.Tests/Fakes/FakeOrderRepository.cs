using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class FakeOrderRepository(params Order[] orders) : IOrderRepository
{
    private readonly List<Order> _orders = [.. orders];

    public IReadOnlyList<Order> Orders => _orders;

    public bool HasActiveOrder { get; set; }

    public Error? NextAddError { get; set; }

    public Error? NextUpdateError { get; set; }

    public Task<Result<Order>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = _orders.Find(candidate => candidate.Id == id);
        return Task.FromResult(order is null ? OrderErrors.NotFound(id) : Result<Order>.Success(order));
    }

    public Task<bool> HasActiveOrderAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default) =>
        Task.FromResult(HasActiveOrder || _orders.Exists(order =>
            order.StudentId == studentId && order.MenuDate == menuDate && order.Status != OrderStatus.Cancelled));

    public Task<Result<Order>> AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (NextAddError is { } error)
        {
            NextAddError = null;
            return Task.FromResult<Result<Order>>(error);
        }

        _orders.Add(order);
        return Task.FromResult<Result<Order>>(order);
    }

    public Task<Result<Order>> UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (NextUpdateError is { } error)
        {
            NextUpdateError = null;
            return Task.FromResult<Result<Order>>(error);
        }

        return Task.FromResult(_orders.Contains(order) ? Result<Order>.Success(order) : OrderErrors.NotFound(order.Id));
    }
}
