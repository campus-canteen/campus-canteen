namespace CampusCanteen.Api.Features.Orders.MarkPickedUp;

public sealed record MarkPickedUpRequest(Guid Id)
{
    public MarkPickedUpCommand ToCommand() => new(Id);
}
