using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.GetStudentAccounts;

/// <summary>One page of students; <paramref name="TotalCount"/> counts every match of the search.</summary>
public sealed record GetStudentAccountsResponse(
    IReadOnlyList<StudentAccountResponse> Students,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static GetStudentAccountsResponse From(StudentAccountsPage page, int pageNumber, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(page);
        return new(page.Students.Select(StudentAccountResponse.From).ToArray(), pageNumber, pageSize, page.TotalCount);
    }
}
