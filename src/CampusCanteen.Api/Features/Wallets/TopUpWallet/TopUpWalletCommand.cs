namespace CampusCanteen.Api.Features.Wallets.TopUpWallet;

/// <summary>Cash paid in at the counter: the student by email and the amount in RON; <paramref name="ByAccountId"/> is the counter staff signed in.</summary>
public sealed record TopUpWalletCommand(Guid ByAccountId, string? Email, decimal? Amount);
