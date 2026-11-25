using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.GetDayOrders;

/// <summary><c>GET /api/v1/orders?date=</c>: UC-19, one day's orders for counter staff to hand out (README §7, R16).</summary>
public static class GetDayOrdersEndpoint
{
    public const string Name = "GetDayOrders";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync).WithName(Name).RequireAuthorization(Policies.CounterStaff);

    private static async Task<Results<Ok<GetDayOrdersResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetDayOrdersRequest request,
        IQueryHandler<GetDayOrdersQuery, GetDayOrdersResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
