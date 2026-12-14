namespace CampusCanteen.Api.Features.Accounts.UpdateMyProfile;

/// <summary>
/// <paramref name="AccountId"/> is the signed-in account (D42). <c>null</c> keeps a value; <paramref name="HiddenAllergens"/>
/// are names (R22), <c>[]</c> hides none.
/// </summary>
public sealed record UpdateMyProfileCommand(
    Guid AccountId,
    string? Name,
    string? Language,
    IReadOnlyList<string?>? HiddenAllergens);
