using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Accounts.GetStudentAccounts;

/// <summary>
/// The administrator's student list (R18 widened by D68): one page of the students, active or not, by name then email,
/// optionally searched by name or email. A page below 1 is refused; no match is an empty page, never a 404.
/// </summary>
public sealed class GetStudentAccountsHandler(IStudentAccountsReader students, IOptions<CanteenOptions> options)
    : IQueryHandler<GetStudentAccountsQuery, GetStudentAccountsResponse>
{
    private readonly int _pageSize = options.Value.StudentAccountsPageSize;

    public async Task<Result<GetStudentAccountsResponse>> HandleAsync(GetStudentAccountsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < 1)
        {
            return AccountErrors.InvalidPage;
        }

        var page = await students.GetAsync(query.Search, (query.Page - 1) * _pageSize, _pageSize, cancellationToken);
        return GetStudentAccountsResponse.From(page, query.Page, _pageSize);
    }
}
