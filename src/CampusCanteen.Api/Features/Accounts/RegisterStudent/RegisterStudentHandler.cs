using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.RegisterStudent;

/// <summary>A student makes their own account (D42: only students register). R15: one account per email.</summary>
public sealed class RegisterStudentHandler(IAccountRepository accounts, IPasswordHasher hasher, IUnitOfWork unitOfWork)
    : ICommandHandler<RegisterStudentCommand, AccountResponse>
{
    public async Task<Result<AccountResponse>> HandleAsync(RegisterStudentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // The request first: a malformed one is a 400 whatever is stored, and a bad password is never hashed.
        var valid = Account.CanCreate(command.Email, command.Name, command.Password);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        if (await accounts.ExistsWithEmailAsync(command.Email!, cancellationToken))
        {
            return AccountErrors.EmailTaken;
        }

        // CanCreate accepted the email and the name, and the hash is never empty, so Create cannot fail here.
        var account = Account.Create(command.Email, command.Name, hasher.Hash(command.Password!), AccountRole.Student).Value;
        var added = await accounts.AddAsync(account, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? AccountResponse.From(account) : saved.Error;
    }
}
