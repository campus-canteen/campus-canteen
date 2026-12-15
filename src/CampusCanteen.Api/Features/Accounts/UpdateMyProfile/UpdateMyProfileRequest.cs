namespace CampusCanteen.Api.Features.Accounts.UpdateMyProfile;

/// <summary>The body; a field left out keeps its value, so the language switch sends only <c>language</c> (D68).</summary>
public sealed record UpdateMyProfileRequest(
    string? Name,
    string? Language,
    IReadOnlyList<string?>? HiddenAllergens,
    IReadOnlyList<string?>? EmailNotifications = null)
{
    public UpdateMyProfileCommand ToCommand(Guid accountId) => new(accountId, Name, Language, HiddenAllergens)
    {
        EmailNotifications = EmailNotifications,
    };
}
