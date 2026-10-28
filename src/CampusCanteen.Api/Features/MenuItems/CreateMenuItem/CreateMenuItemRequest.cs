namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public sealed record CreateMenuItemRequest(string? Name, string? Category, decimal Price)
{
    public CreateMenuItemCommand ToCommand() => new(Name, Category, Price);
}
