namespace CampusCanteen.Api.Features.Accounts.GetStudentAccounts;

/// <summary>The search text (<c>null</c> or blank: every student) and a 1-based page.</summary>
public sealed record GetStudentAccountsQuery(string? Search, int Page);
