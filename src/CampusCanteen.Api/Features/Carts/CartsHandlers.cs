using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Carts.GetCart;
using CampusCanteen.Api.Features.Carts.SaveCart;

namespace CampusCanteen.Api.Features.Carts;

public static class CartsHandlers
{
    public static IServiceCollection AddCartsHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetCartQuery, GetCartResponse>, GetCartHandler>();
        services.AddScoped<ICommandHandler<SaveCartCommand>, SaveCartHandler>();
        return services;
    }
}
