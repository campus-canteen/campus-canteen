namespace CampusCanteen.Api.Features.Accounts.GetStudentAccounts;

/// <summary>The optional <c>search</c> and <c>page</c> from the query string, bound with <c>[AsParameters]</c>.</summary>
public sealed record GetStudentAccountsRequest(string? Search, int? Page)
{
    public GetStudentAccountsQuery ToQuery() => new(Search, Page ?? 1);
}
