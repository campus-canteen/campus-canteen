namespace CampusCanteen.Api.Features.Accounts.SeedAccounts;

public sealed record SeedAccountsCommand(IReadOnlyList<SeedAccount> Accounts);
