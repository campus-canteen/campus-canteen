namespace CampusCanteen.Domain.DailyMenus;

public interface IDailyMenuRepository
{
    Task<Result<DailyMenu>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default);
    Task<Result<DailyMenu>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<DailyMenu>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DailyMenu>> GetAllAsync(DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default);
    Task<Result<DailyMenu>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
