namespace CampusCanteen.Api.Features.Orders.UndoOrderMark;

public sealed record UndoOrderMarkRequest(Guid Id)
{
    public UndoOrderMarkCommand ToCommand() => new(Id);
}
