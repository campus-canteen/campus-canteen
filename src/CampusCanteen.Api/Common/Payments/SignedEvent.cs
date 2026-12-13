namespace CampusCanteen.Api.Common.Payments;

/// <summary>An event's body and the <c>Stripe-Signature</c> header it goes with.</summary>
public sealed record SignedEvent(string Payload, string Signature);
