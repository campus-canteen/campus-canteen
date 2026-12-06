using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.UndoOrderMark;

public static class UndoOrderMarkEndpoint
{
    public const string Name = "UndoOrderMark";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:guid}/undo-mark", HandleAsync).WithName(Name).RequireAuthorization(Policies.CounterStaff);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] UndoOrderMarkRequest request,
        ICommandHandler<UndoOrderMarkCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
