using System.Globalization;

using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Wallets;

using Stripe;
using Stripe.Checkout;

namespace CampusCanteen.Api.Common.Payments;

/// <summary>
/// Reads an event Stripe signed (D67), for Stripe's own events and the fake provider's alike: the signature first, over the
/// body exactly as it arrived and at most five minutes old by <see cref="TimeProvider"/>, then what the event says. Only a
/// paid test-mode checkout that this API opened is a top-up: its metadata, which only a holder of the secret key can write,
/// names the student and the amount asked for, and the amount Stripe took must be the same. Anything else signed (another
/// event, a checkout made elsewhere) has nothing to credit; a checkout that is not credited is logged.
/// </summary>
public sealed partial class StripeEventReader(TimeProvider time, ILogger<StripeEventReader> logger)
{
    /// <summary>The metadata a checkout carries: whose wallet, and how much in bani (the currency's smallest unit).</summary>
    public const string StudentIdKey = "studentId";

    public const string AmountKey = "amountBani";

    public const string Currency = "ron";

    public const string Paid = "paid";

    private const long ToleranceSeconds = 300;

    public static long ToBani(decimal amount) => decimal.ToInt64(amount * 100m);

    public Result<PaymentEvent> Read(string payload, string? signature, string webhookSecret)
    {
        if (string.IsNullOrWhiteSpace(signature))
        {
            return PaymentErrors.InvalidSignature;
        }

        Event stripeEvent;
        try
        {
            // The account's API version may differ from the library's: the few fields read here are the same in both.
            stripeEvent = EventUtility.ConstructEvent(
                payload, signature, webhookSecret, ToleranceSeconds, time.GetUtcNow().ToUnixTimeSeconds(), throwOnApiVersionMismatch: false);
        }
        catch (Exception exception) when (exception is StripeException or FormatException or OverflowException)
        {
            // A signature that does not match, is too old, or is not written as Stripe writes it: anyone can send one.
            return PaymentErrors.InvalidSignature;
        }

        return stripeEvent.Type == EventTypes.CheckoutSessionCompleted && stripeEvent.Data?.Object is Session session
            ? ReadSession(session)
            : PaymentEvent.NothingToCredit;
    }

    private PaymentEvent ReadSession(Session session)
    {
        if (session.Livemode || session.PaymentStatus != Paid)
        {
            LogIgnored(logger, session.Id, "it is not a paid test payment");
            return PaymentEvent.NothingToCredit;
        }

        if (ReadMetadata(session) is not { } asked)
        {
            LogIgnored(logger, session.Id, "this API did not open it");
            return PaymentEvent.NothingToCredit;
        }

        if (session.Currency != Currency || session.AmountTotal != asked.Bani)
        {
            LogIgnored(logger, session.Id, "the amount taken is not the amount asked for");
            return PaymentEvent.NothingToCredit;
        }

        return new PaymentEvent(new PaidTopUp(session.Id, asked.StudentId, asked.Bani / 100m));
    }

    private static (Guid StudentId, long Bani)? ReadMetadata(Session session)
    {
        var metadata = session.Metadata ?? [];
        return Guid.TryParse(metadata.GetValueOrDefault(StudentIdKey), out var studentId)
            && long.TryParse(metadata.GetValueOrDefault(AmountKey), NumberStyles.None, CultureInfo.InvariantCulture, out var bani)
            && bani > 0
                ? (studentId, bani)
                : null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Checkout {SessionId} was not credited: {Reason} (D67).")]
    private static partial void LogIgnored(ILogger logger, string sessionId, string reason);
}
