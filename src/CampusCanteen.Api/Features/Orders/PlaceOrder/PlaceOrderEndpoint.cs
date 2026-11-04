using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public static class PlaceOrderEndpoint
{
    public const string Name = "PlaceOrder";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", HandleAsync).WithName(Name);

    private static async Task<Results<Created<PlaceOrderResponse>, ProblemHttpResult>> HandleAsync(
        PlaceOrderRequest request,
        ICommandHandler<PlaceOrderCommand, PlaceOrderResponse> handler,
        CancellationToken cancellationToken)
    {
        // No Location header: the brief has no endpoint that reads one order back (D24).
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.Created((string?)null, result.Value) : result.Error.ToProblem();
    }
}
