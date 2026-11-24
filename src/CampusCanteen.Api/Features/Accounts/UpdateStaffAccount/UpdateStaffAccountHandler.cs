using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;

/// <summary>
/// The administrator moves a staff account between manager and counter staff, deactivates it or reactivates it (R18).
/// A student's or an administrator's id is <c>Account.NotFound</c>, as an unknown id. The account's open sessions end at
/// their next request when it is deactivated or its role changes (<c>SessionCheck</c>).
/// </summary>
public sealed class UpdateStaffAccountHandler(IAccountRepository accounts, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateStaffAccountCommand, StaffAccountResponse>
{
    public async Task<Result<StaffAccountResponse>> HandleAsync(UpdateStaffAccountCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // The request first: a role that is not a staff role is a 400 whatever is stored.
        AccountRole? role = null;
        if (command.Role is not null)
        {
            var parsed = Account.ParseStaffRole(command.Role);
            if (parsed.IsFailure)
            {
                return parsed.Error;
            }

            role = parsed.Value;
        }

        var account = await accounts.GetByIdAsync(command.Id, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        var changed = account.Value.ChangeStaff(role, command.IsActive);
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
        return saved.IsSuccess ? StaffAccountResponse.From(account.Value) : saved.Error;
    }
}
