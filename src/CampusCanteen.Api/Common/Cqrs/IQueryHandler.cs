using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Common.Cqrs;

/// <summary>
/// Runs one query: a use case that only reads. A query handler never changes state and never uses the unit of work.
/// </summary>
public interface IQueryHandler<in TQuery, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
