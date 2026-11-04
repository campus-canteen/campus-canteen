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
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);

        return result.IsSuccess ? TypedResults.Created($"/api/v1/orders/{result.Value.Id}", result.Value) : result.Error.ToProblem();
    }
}
