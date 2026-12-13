namespace CampusCanteen.Api.Features.Wallets.TopUpWallet;

/// <summary>The body of <c>POST /api/v1/wallets/top-ups</c>: the student's email and the amount in RON.</summary>
public sealed record TopUpWalletRequest(string? Email, decimal? Amount)
{
    public TopUpWalletCommand ToCommand(Guid byAccountId) => new(byAccountId, Email, Amount);
}
