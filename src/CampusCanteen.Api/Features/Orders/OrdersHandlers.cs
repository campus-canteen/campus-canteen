using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Orders.PlaceOrder;

namespace CampusCanteen.Api.Features.Orders;

public static class OrdersHandlers
{
    public static IServiceCollection AddOrdersHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<PlaceOrderCommand, PlaceOrderResponse>, PlaceOrderHandler>();
        return services;
    }
}
