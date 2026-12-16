using CampusCanteen.Api.Common.Cqrs;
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

public static class OrdersHandlers
{
    public static IServiceCollection AddOrdersHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<PlaceOrderCommand, PlaceOrderResponse>, PlaceOrderHandler>();
        services.AddScoped<ICommandHandler<UpdateOrderCommand, UpdateOrderResponse>, UpdateOrderHandler>();
        services.AddScoped<ICommandHandler<CancelOrderCommand>, CancelOrderHandler>();
        services.AddScoped<ICommandHandler<MarkPickedUpCommand>, MarkPickedUpHandler>();
        services.AddScoped<ICommandHandler<MarkNoShowCommand>, MarkNoShowHandler>();
        services.AddScoped<ICommandHandler<UndoOrderMarkCommand>, UndoOrderMarkHandler>();
        services.AddScoped<ICommandHandler<RateOrderDishesCommand>, RateOrderDishesHandler>();
        services.AddScoped<IQueryHandler<GetMyOrdersQuery, GetMyOrdersResponse>, GetMyOrdersHandler>();
        services.AddScoped<IQueryHandler<GetMySpendingQuery, GetMySpendingResponse>, GetMySpendingHandler>();
        services.AddScoped<IQueryHandler<GetDayOrdersQuery, GetDayOrdersResponse>, GetDayOrdersHandler>();
        return services;
    }
}
