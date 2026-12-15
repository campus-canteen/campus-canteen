namespace CampusCanteen.Api.Features.Accounts.UpdateMyProfile;

/// <summary>
/// <paramref name="AccountId"/> is the signed-in account (D42). <c>null</c> keeps a value; <paramref name="HiddenAllergens"/>
/// are names (R22), <c>[]</c> hides none; <see cref="EmailNotifications"/> are the kinds of notification a student also
/// wants by email (D70), by name, <c>[]</c> none.
/// </summary>
public sealed record UpdateMyProfileCommand(
    Guid AccountId,
    string? Name,
    string? Language,
    IReadOnlyList<string?>? HiddenAllergens)
{
    public IReadOnlyList<string?>? EmailNotifications { get; init; }
}
