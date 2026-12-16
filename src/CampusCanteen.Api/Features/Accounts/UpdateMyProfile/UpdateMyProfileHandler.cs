using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Features.Accounts.UpdateMyProfile;

/// <summary>
/// The signed-in account changes its own profile (R36, D68): the name, the language every email is written in, and a
/// student's hidden allergens. The allergen names are turned into flags first (<c>MenuItem.UnknownAllergen</c>, 400,
/// whatever is stored); the domain checks the rest, all or nothing. The email can't change (D53).
/// </summary>
public sealed class UpdateMyProfileHandler(IAccountRepository accounts, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateMyProfileCommand, ProfileResponse>
{
    public async Task<Result<ProfileResponse>> HandleAsync(UpdateMyProfileCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var change = ParseChange(command);
        if (change.IsFailure)
        {
            return change.Error;
        }

        // The session check has just read this account; it is gone only if deleted in between (404).
        var account = await accounts.GetByIdAsync(command.AccountId, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        var changed = account.Value.ChangeProfile(change.Value);
        if (changed.IsFailure)
        {
            return changed.Error;
        }

        var updated = await accounts.UpdateAsync(account.Value, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? ProfileResponse.From(account.Value) : saved.Error;
    }

    /// <summary>
    /// The names first (R22's allergens, then D70's kinds of notification), so an unknown one is a 400 whatever is
    /// stored; a list left out stays <c>null</c> and keeps the account's own.
    /// </summary>
    private static Result<ProfileChange> ParseChange(UpdateMyProfileCommand command)
    {
        var hidden = command.HiddenAllergens is null ? null : AllergenList.Parse(command.HiddenAllergens);
        if (hidden is { IsFailure: true })
        {
            return hidden.Error;
        }

        var kinds = command.EmailNotifications is null ? null : NotificationKindList.Parse(command.EmailNotifications);
        if (kinds is { IsFailure: true })
        {
            return kinds.Error;
        }

        return new ProfileChange(command.Name, command.Language, hidden?.Value, kinds?.Value);
    }
}
