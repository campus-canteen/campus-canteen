using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.SignIn;

/// <summary>
/// Checks an email and a password and returns the account they belong to (D42). It changes nothing stored, so it has
/// no unit of work; the endpoint issues the cookie. An unknown email, an empty field and a wrong password all give the
/// same <c>Account.InvalidCredentials</c> (401).
/// </summary>
public sealed class SignInHandler(IAccountRepository accounts, IPasswordHasher hasher)
    : ICommandHandler<SignInCommand, AccountResponse>
{
    public async Task<Result<AccountResponse>> HandleAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrEmpty(command.Password))
        {
            return AccountErrors.InvalidCredentials;
        }

        var account = await accounts.GetByEmailAsync(command.Email, cancellationToken);
        if (account.IsFailure || !hasher.Verify(account.Value.PasswordHash, command.Password))
        {
            return AccountErrors.InvalidCredentials;
        }

        return AccountResponse.From(account.Value);
    }
}
