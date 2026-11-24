using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.GetStaffAccounts;

/// <summary>Every canteen staff account, active or not (R18). Students and administrators are not listed.</summary>
public sealed class GetStaffAccountsHandler(IAccountRepository accounts)
    : IQueryHandler<GetStaffAccountsQuery, IReadOnlyList<StaffAccountResponse>>
{
    public async Task<Result<IReadOnlyList<StaffAccountResponse>>> HandleAsync(
        GetStaffAccountsQuery query, CancellationToken cancellationToken)
    {
        var staff = await accounts.GetStaffAsync(cancellationToken);
        return Result<IReadOnlyList<StaffAccountResponse>>.Success([.. staff.Select(StaffAccountResponse.From)]);
    }
}
