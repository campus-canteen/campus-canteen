namespace CampusCanteen.Api.Features.Orders.MarkNoShow;

public sealed record MarkNoShowRequest(Guid Id)
{
    public MarkNoShowCommand ToCommand() => new(Id);
}
