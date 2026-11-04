using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.GetMyOrders;

/// <summary><c>GET /api/v1/students/{studentId}/orders?from=&amp;to=&amp;page=</c>: UC-08 (README §7).</summary>
public static class GetMyOrdersEndpoint
{
    public const string Name = "GetMyOrders";

    /// <summary>Maps onto the <c>/students</c> group: the orders are read per student.</summary>
    public static void Map(RouteGroupBuilder students) =>
        students.MapGet("/{studentId:guid}/orders", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<GetMyOrdersResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetMyOrdersRequest request,
        IQueryHandler<GetMyOrdersQuery, GetMyOrdersResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
