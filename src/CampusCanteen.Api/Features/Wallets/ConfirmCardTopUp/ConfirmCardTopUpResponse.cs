namespace CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;

/// <summary>
/// What became of the event: <c>Credited</c>, <c>AlreadyCredited</c> (sent twice) or <c>Ignored</c> (nothing of ours to
/// credit). Each is a 200, since the provider sends again whatever is refused; its dashboard and CLI show this body.
/// </summary>
public sealed record ConfirmCardTopUpResponse(string Outcome)
{
    public static ConfirmCardTopUpResponse Credited { get; } = new("Credited");

    public static ConfirmCardTopUpResponse AlreadyCredited { get; } = new("AlreadyCredited");

    public static ConfirmCardTopUpResponse Ignored { get; } = new("Ignored");
}
