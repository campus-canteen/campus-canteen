using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Carts.GetCart;

/// <summary>
/// UC-25: the signed-in student's cart for a menu date (D60). No cart, or a day whose orders have closed (R1), is an
/// empty cart, never a 404: the UI then starts from nothing.
/// </summary>
public sealed class GetCartHandler(ICartRepository carts, CanteenClock clock) : IQueryHandler<GetCartQuery, GetCartResponse>
{
    public async Task<Result<GetCartResponse>> HandleAsync(GetCartQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.MenuDate == default)
        {
            return CartErrors.MenuDateRequired;
        }

        if (clock.IsPastCutoff(query.MenuDate))
        {
            return GetCartResponse.Empty(query.MenuDate);
        }

        var cart = await carts.GetAsync(query.StudentId, query.MenuDate, cancellationToken);
        return cart.IsSuccess ? GetCartResponse.From(cart.Value) : GetCartResponse.Empty(query.MenuDate);
    }
}
