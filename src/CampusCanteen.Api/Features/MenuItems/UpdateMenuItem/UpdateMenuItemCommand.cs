namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <param name="IsActive"><c>null</c> keeps the current state.</param>
/// <param name="Description"><c>null</c> keeps the current description; empty clears it.</param>
/// <param name="Allergens"><c>null</c> keeps the current allergens; empty clears them.</param>
public sealed record UpdateMenuItemCommand(Guid Id, string? Name, string? Category, decimal Price, bool? IsActive, string? Description = null, IReadOnlyList<string?>? Allergens = null)
{
    /// <summary>The staff account acting, from the sign-in cookie: the audit entry's actor (R45).</summary>
    public required Guid ByAccountId { get; init; }
}
