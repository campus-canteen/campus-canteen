namespace CampusCanteen.Api.Features.Wallets.GetMyWallet;

/// <summary>The optional <c>page</c> from the query string, bound with <c>[AsParameters]</c>; the student is the signed-in account (D42).</summary>
public sealed record GetMyWalletRequest(int? Page)
{
    public GetMyWalletQuery ToQuery(Guid studentId) => new(studentId, Page ?? 1);
}
