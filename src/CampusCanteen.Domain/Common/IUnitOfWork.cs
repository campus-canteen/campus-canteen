namespace CampusCanteen.Domain.Common;

/// <summary>
/// Commits everything a command changed, in one go. A command handler calls it exactly once, last. A failure (for
/// example a concurrent write, R5) is a <see cref="Result"/> error, never an exception.
/// </summary>
public interface IUnitOfWork
{
    Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default);
}
