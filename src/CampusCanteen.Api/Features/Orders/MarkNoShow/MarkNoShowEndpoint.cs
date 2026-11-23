using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.MarkNoShow;

public static class MarkNoShowEndpoint
{
    public const string Name = "MarkNoShow";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:guid}/no-show", HandleAsync).WithName(Name).RequireAuthorization(Policies.CounterStaff);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] MarkNoShowRequest request,
        ICommandHandler<MarkNoShowCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
