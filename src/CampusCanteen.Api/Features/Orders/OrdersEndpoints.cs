using CampusCanteen.Api.Features.Orders.PlaceOrder;

namespace CampusCanteen.Api.Features.Orders;

public static class OrdersEndpoints
{
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders").WithTags("Orders");
        PlaceOrderEndpoint.Map(group);
        return app;
    }
}
