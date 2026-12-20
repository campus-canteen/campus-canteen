using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;

/// <summary>
/// The administrator moves a staff account between manager and counter staff, deactivates it or reactivates it (R18).
/// A student's or an administrator's id is <c>Account.NotFound</c>, as an unknown id. When it is deactivated or its role
/// changes, the account's sessions are removed (R44), so they end at their next request. A change of role or state gets
/// its audit entry with the new ones (R45); a request that changes nothing gets none.
/// </summary>
public sealed class UpdateStaffAccountHandler(
    IAccountRepository accounts,
    IAccountSessionRepository sessions,
    AuditTrail audit,
    IUnitOfWork unitOfWork)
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

        var before = (account.Value.Role, account.Value.IsActive);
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

        await RecordChangeAsync(account.Value, before, command.ByAccountId, cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? StaffAccountResponse.From(account.Value) : saved.Error;
    }

    private async Task RecordChangeAsync(Account account, (AccountRole Role, bool IsActive) before, Guid byAccountId, CancellationToken cancellationToken)
    {
        // R44: a deactivated account, or one whose role changed, keeps no session.
        if (!account.IsActive || account.Role != before.Role)
        {
            await sessions.RemoveForAccountAsync(account.Id, keep: null, cancellationToken);
        }

        if (account.Role != before.Role || account.IsActive != before.IsActive)
        {
            await audit.RecordAsync(
                new NewAuditEntry(byAccountId, AuditAction.StaffChanged, account.Id) { Role = account.Role, IsActive = account.IsActive },
                cancellationToken);
        }
    }
}
