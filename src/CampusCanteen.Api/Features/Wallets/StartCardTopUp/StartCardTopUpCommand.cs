namespace CampusCanteen.Api.Features.Wallets.StartCardTopUp;

/// <summary>The signed-in student wants to pay <paramref name="Amount"/> RON into their wallet by card.</summary>
public sealed record StartCardTopUpCommand(Guid StudentId, decimal? Amount);
