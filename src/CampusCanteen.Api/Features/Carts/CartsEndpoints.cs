using CampusCanteen.Api.Features.Carts.GetCart;
using CampusCanteen.Api.Features.Carts.SaveCart;

namespace CampusCanteen.Api.Features.Carts;

public static class CartsEndpoints
{
    /// <summary>The signed-in student's carts, one per menu date (D60): <c>/cart</c>, the student taken from the cookie.</summary>
    public static IEndpointRouteBuilder MapCartsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/cart").WithTags("Cart");
        GetCartEndpoint.Map(group);
        SaveCartEndpoint.Map(group);
        return app;
    }
}
