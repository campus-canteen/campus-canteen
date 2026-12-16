using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Api.Features.Orders.GetDayOrders;
using CampusCanteen.Api.Features.Orders.GetMyOrders;
using CampusCanteen.Api.Features.Orders.GetMySpending;
using CampusCanteen.Api.Features.Orders.MarkNoShow;
using CampusCanteen.Api.Features.Orders.MarkPickedUp;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Orders.RateOrderDishes;
using CampusCanteen.Api.Features.Orders.UndoOrderMark;
using CampusCanteen.Api.Features.Orders.UpdateOrder;

namespace CampusCanteen.Api.Features.Orders;

public static class OrdersEndpoints
{
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders").WithTags("Orders");
        PlaceOrderEndpoint.Map(group);
        UpdateOrderEndpoint.Map(group);
        CancelOrderEndpoint.Map(group);
        MarkPickedUpEndpoint.Map(group);
        MarkNoShowEndpoint.Map(group);
        UndoOrderMarkEndpoint.Map(group);
        RateOrderDishesEndpoint.Map(group);
        GetDayOrdersEndpoint.Map(group);

        // The signed-in student's own orders and what they paid for them: /me/orders and /me/spending, the student
        // taken from the cookie (README §7, D42).
        var me = app.MapGroup("/me").WithTags("Orders");
        GetMyOrdersEndpoint.Map(me);
        GetMySpendingEndpoint.Map(me);
        return app;
    }
}
