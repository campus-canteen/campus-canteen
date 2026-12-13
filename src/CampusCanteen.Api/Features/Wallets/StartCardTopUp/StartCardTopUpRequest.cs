namespace CampusCanteen.Api.Features.Wallets.StartCardTopUp;

/// <summary>The body of <c>POST /api/v1/me/wallet/card-top-ups</c>: the amount in RON.</summary>
public sealed record StartCardTopUpRequest(decimal? Amount)
{
    public StartCardTopUpCommand ToCommand(Guid studentId) => new(studentId, Amount);
}
