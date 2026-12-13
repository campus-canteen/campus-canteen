namespace CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;

/// <summary>An event as the provider sent it: the body, unchanged, and its signature.</summary>
public sealed record ConfirmCardTopUpCommand(string Payload, string? Signature);
