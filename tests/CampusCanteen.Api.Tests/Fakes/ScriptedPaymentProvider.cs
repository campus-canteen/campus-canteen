using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>An <see cref="IPaymentProvider"/> that answers what the test says and keeps what it was asked (D67).</summary>
public sealed class ScriptedPaymentProvider : IPaymentProvider
{
    private readonly List<CardTopUp> _started = [];

    public IReadOnlyList<CardTopUp> Started => _started;

    public Result<CardCheckout> Checkout { get; init; } = new CardCheckout("cs_test_1_secret", "pk_test_1");

    public Result<PaymentEvent> Event { get; init; } = PaymentEvent.NothingToCredit;

    /// <summary>The body and signature of the last event read.</summary>
    public (string Payload, string? Signature)? LastRead { get; private set; }

    public Task<Result<CardCheckout>> StartCheckoutAsync(CardTopUp topUp, CancellationToken cancellationToken = default)
    {
        _started.Add(topUp);
        return Task.FromResult(Checkout);
    }

    public Result<PaymentEvent> ReadEvent(string payload, string? signature)
    {
        LastRead = (payload, signature);
        return Event;
    }
}
