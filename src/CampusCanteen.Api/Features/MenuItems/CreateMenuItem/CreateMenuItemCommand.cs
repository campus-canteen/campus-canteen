namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

/// <param name="Allergens">Names from the EU's list of 14 (R22); <c>null</c> or empty is none.</param>
public sealed record CreateMenuItemCommand(string? Name, string? Category, decimal Price, string? Description = null, IReadOnlyList<string?>? Allergens = null)
{
    /// <summary>The staff account acting, from the sign-in cookie: the audit entry's actor (R45).</summary>
    public required Guid ByAccountId { get; init; }
}
