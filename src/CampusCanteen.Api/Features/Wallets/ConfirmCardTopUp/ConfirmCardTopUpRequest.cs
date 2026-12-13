namespace CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;

/// <summary>
/// The body of <c>POST /api/v1/payments/stripe/webhook</c>, kept as the text that arrived, since the signature in the
/// <c>Stripe-Signature</c> header covers every byte of it.
/// </summary>
public sealed record ConfirmCardTopUpRequest(string Payload, string? Signature)
{
    public const string SignatureHeader = "Stripe-Signature";

    /// <summary>Minimal APIs call this to bind the parameter: no JSON binding, which would lose the exact text.</summary>
    public static async ValueTask<ConfirmCardTopUpRequest> BindAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        using var reader = new StreamReader(context.Request.Body);
        var payload = await reader.ReadToEndAsync(context.RequestAborted);
        return new(payload, context.Request.Headers[SignatureHeader]);
    }

    public ConfirmCardTopUpCommand ToCommand() => new(Payload, Signature);
}
