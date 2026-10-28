using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Common.Cqrs;

/// <summary>
/// Runs one command: a use case that changes state. Expected failures come back as <see cref="Result"/> errors, never
/// as exceptions. One hand-written implementation per command, registered by this interface (no mediator).
/// </summary>
public interface ICommandHandler<in TCommand, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

/// <summary>A command with nothing to return on success (for example a delete).</summary>
public interface ICommandHandler<in TCommand>
{
    Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken);
}
