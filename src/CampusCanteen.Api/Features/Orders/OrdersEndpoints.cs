using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Api.Features.Orders.GetMyOrders;
using CampusCanteen.Api.Features.Orders.MarkNoShow;
using CampusCanteen.Api.Features.Orders.MarkPickedUp;
using CampusCanteen.Api.Features.Orders.PlaceOrder;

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

        // A student's orders are read under the student: /students/{studentId}/orders (README §7).
        var students = app.MapGroup("/students").WithTags("Orders");
        GetMyOrdersEndpoint.Map(students);
        return app;
    }
}
