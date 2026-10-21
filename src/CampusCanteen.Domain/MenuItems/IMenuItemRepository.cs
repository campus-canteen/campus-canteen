namespace CampusCanteen.Domain.MenuItems;

public interface IMenuItemRepository
{
    Task<Result<MenuItem>> AddAsync(MenuItem item, CancellationToken cancellationToken = default);
    Task<Result<MenuItem>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<MenuItem>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
