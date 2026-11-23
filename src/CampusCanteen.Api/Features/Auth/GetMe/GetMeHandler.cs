using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.GetMe;

/// <summary>The signed-in account, read fresh from the store (the cookie keeps only its id and role).</summary>
public sealed class GetMeHandler(IAccountRepository accounts) : IQueryHandler<GetMeQuery, AccountResponse>
{
    public async Task<Result<AccountResponse>> HandleAsync(GetMeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var account = await accounts.GetByIdAsync(query.AccountId, cancellationToken);
        return account.IsSuccess ? AccountResponse.From(account.Value) : account.Error;
    }
}
