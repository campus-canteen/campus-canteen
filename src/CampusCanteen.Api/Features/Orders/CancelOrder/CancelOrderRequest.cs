namespace CampusCanteen.Api.Features.Orders.CancelOrder;

public sealed record CancelOrderRequest(Guid Id)
{
    public CancelOrderCommand ToCommand() => new(Id);
}
