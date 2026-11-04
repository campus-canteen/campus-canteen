using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Api.Features.Orders.MarkPickedUp;
using CampusCanteen.Api.Features.Orders.MarkNoShow;

namespace CampusCanteen.Api.Features.Orders;

public static class OrdersEndpoints
{
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders").WithTags("Orders");
        PlaceOrderEndpoint.Map(group);
        CancelOrderEndpoint.Map(group);
        MarkPickedUpEndpoint.Map(group);
        MarkNoShowEndpoint.Map(group);
        return app;
    }
}
