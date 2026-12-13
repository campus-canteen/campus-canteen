namespace CampusCanteen.Api.Features.Wallets.PayOutWallet;

/// <summary>The body of <c>POST /api/v1/wallets/payouts</c>: the student's email.</summary>
public sealed record PayOutWalletRequest(string? Email)
{
    public PayOutWalletCommand ToCommand(Guid byAccountId) => new(byAccountId, Email);
}
