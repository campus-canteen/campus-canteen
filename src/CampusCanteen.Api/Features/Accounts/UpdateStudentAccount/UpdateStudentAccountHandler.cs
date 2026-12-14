using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;

/// <summary>
/// The administrator deactivates or reactivates a student (R18 widened by D68). <c>isActive</c> is required
/// (<c>Account.IsActiveRequired</c>, 400, whatever is stored); a staff or administrator id is <c>Account.NotFound</c>, as
/// an unknown id. A deactivated student's sessions end at their next request (<c>SessionCheck</c>); their orders stay.
/// </summary>
public sealed class UpdateStudentAccountHandler(IAccountRepository accounts, IUnitOfWork unitOfWork)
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

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? StudentAccountResponse.From(account.Value) : saved.Error;
    }
}
