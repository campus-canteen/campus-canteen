using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;

/// <summary>
/// The administrator deactivates or reactivates a student (R18 widened by D68). <c>isActive</c> is required
/// (<c>Account.IsActiveRequired</c>, 400, whatever is stored); a staff or administrator id is <c>Account.NotFound</c>, as
/// an unknown id. A deactivated student's sessions are removed (R44), so they end at their next request and a
/// reactivation does not bring them back; their orders stay. A change of state gets its audit entry (R45), a request that
/// changes nothing none.
/// </summary>
public sealed class UpdateStudentAccountHandler(
    IAccountRepository accounts,
    IAccountSessionRepository sessions,
    AuditTrail audit,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateStudentAccountCommand, StudentAccountResponse>
{
    public async Task<Result<StudentAccountResponse>> HandleAsync(UpdateStudentAccountCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.IsActive is not { } isActive)
        {
            return AccountErrors.IsActiveRequired;
        }

        var account = await accounts.GetByIdAsync(command.Id, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        var wasActive = account.Value.IsActive;
        var changed = account.Value.SetStudentActive(isActive);
        if (changed.IsFailure)
        {
            return changed.Error;
        }

        var updated = await accounts.UpdateAsync(account.Value, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        if (!isActive)
        {
            await sessions.RemoveForAccountAsync(account.Value.Id, keep: null, cancellationToken);
        }

        if (wasActive != isActive)
        {
            var action = isActive ? AuditAction.StudentReactivated : AuditAction.StudentDeactivated;
            await audit.RecordAsync(new NewAuditEntry(command.ByAccountId, action, account.Value.Id), cancellationToken);
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? StudentAccountResponse.From(account.Value) : saved.Error;
    }
}
