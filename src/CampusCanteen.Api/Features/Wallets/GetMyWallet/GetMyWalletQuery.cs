namespace CampusCanteen.Api.Features.Wallets.GetMyWallet;

/// <summary>The signed-in student and a 1-based page of their ledger.</summary>
public sealed record GetMyWalletQuery(Guid StudentId, int Page);
