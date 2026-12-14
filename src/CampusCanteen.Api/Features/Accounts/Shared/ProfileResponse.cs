using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.Accounts.Shared;

/// <summary>
/// The signed-in account's own profile (D68): <see cref="AccountResponse"/> plus the chosen <paramref name="Language"/>
/// (<c>en</c>, <c>ro</c>, <c>fr</c>, or <c>null</c> when none was chosen) and the allergens a student hides on the menu,
/// by name in the list's order (always empty for staff). Never the password hash or the TOTP secret.
/// </summary>
public sealed record ProfileResponse(
    Guid Id,
    string Email,
    string Name,
    string Role,
    string? Language,
    IReadOnlyList<string> HiddenAllergens)
{
    public static ProfileResponse From(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return new(
            account.Id,
            account.Email,
            account.Name,
            account.Role.ToString(),
            account.PreferredLanguage,
            AllergenList.Names(account.HiddenAllergens));
    }
}
