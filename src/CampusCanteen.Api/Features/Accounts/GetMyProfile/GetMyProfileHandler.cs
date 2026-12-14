using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.GetMyProfile;

/// <summary>The signed-in account's profile (D68), read fresh from the store; every role.</summary>
public sealed class GetMyProfileHandler(IAccountRepository accounts) : IQueryHandler<GetMyProfileQuery, ProfileResponse>
{
    public async Task<Result<ProfileResponse>> HandleAsync(GetMyProfileQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var account = await accounts.GetByIdAsync(query.AccountId, cancellationToken);
        return account.IsSuccess ? ProfileResponse.From(account.Value) : account.Error;
    }
}
