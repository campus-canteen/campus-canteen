using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;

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

        Allergens? hidden = null;
        if (command.HiddenAllergens is not null)
        {
            var parsed = AllergenList.Parse(command.HiddenAllergens);
            if (parsed.IsFailure)
            {
                return parsed.Error;
            }

            hidden = parsed.Value;
        }

        // The session check has just read this account; it is gone only if deleted in between (404).
        var account = await accounts.GetByIdAsync(command.AccountId, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        var changed = account.Value.ChangeProfile(new ProfileChange(command.Name, command.Language, hidden));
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
}
