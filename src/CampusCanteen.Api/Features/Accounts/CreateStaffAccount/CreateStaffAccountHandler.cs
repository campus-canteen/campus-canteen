using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.CreateStaffAccount;

/// <summary>
/// The administrator makes a canteen manager or counter staff account (R18), active from the start. R15: one account
/// per email, students included. The administrator gives the first password and tells it to the person. The audit log
/// keeps the role (R45); the email is read from the account when the log is read.
/// </summary>
public sealed class CreateStaffAccountHandler(IAccountRepository accounts, IPasswordHasher hasher, AuditTrail audit, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateStaffAccountCommand, StaffAccountResponse>
{
    public async Task<Result<StaffAccountResponse>> HandleAsync(CreateStaffAccountCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // The request first, as SendRegistrationCode: email, name, password, then the role. Nothing is hashed before.
        var valid = Account.CanCreate(command.Email, command.Name, command.Password);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var role = Account.ParseStaffRole(command.Role);
        if (role.IsFailure)
        {
            return role.Error;
        }

        if (await accounts.ExistsWithEmailAsync(command.Email!, cancellationToken))
        {
            return AccountErrors.EmailTaken;
        }

        // CanCreate accepted the details and a staff role has no TOTP secret, so Create cannot fail here.
        var account = Account.Create(command.Email, command.Name, hasher.Hash(command.Password!), role.Value).Value;
        var added = await accounts.AddAsync(account, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error;
        }

        await audit.RecordAsync(
            new NewAuditEntry(command.ByAccountId, AuditAction.StaffCreated, account.Id) { Role = account.Role, IsActive = account.IsActive },
            cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? StaffAccountResponse.From(account) : saved.Error;
    }
}
