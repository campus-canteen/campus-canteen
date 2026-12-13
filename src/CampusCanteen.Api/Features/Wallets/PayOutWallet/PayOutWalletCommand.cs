namespace CampusCanteen.Api.Features.Wallets.PayOutWallet;

/// <summary>The student, by email, whose whole balance the counter pays out in cash; <paramref name="ByAccountId"/> is the counter staff signed in.</summary>
public sealed record PayOutWalletCommand(Guid ByAccountId, string? Email);
