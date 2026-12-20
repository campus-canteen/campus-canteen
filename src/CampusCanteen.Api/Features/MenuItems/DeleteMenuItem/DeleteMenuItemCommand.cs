namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

public sealed record DeleteMenuItemCommand(Guid Id)
{
    /// <summary>The staff account acting, from the sign-in cookie: the audit entry's actor (R45).</summary>
    public required Guid ByAccountId { get; init; }
}
