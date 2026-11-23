using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.MarkPickedUp;

public static class MarkPickedUpEndpoint
{
    public const string Name = "MarkPickedUp";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:guid}/pickup", HandleAsync).WithName(Name).RequireAuthorization(Policies.CounterStaff);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] MarkPickedUpRequest request,
        ICommandHandler<MarkPickedUpCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
