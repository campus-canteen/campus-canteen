namespace CampusCanteen.Domain.Wallets;

/// <summary>
/// A student's prepaid money (aggregate root, D66): one per student, an append-only ledger of <see cref="WalletEntry"/>.
/// The balance is the sum of the entries, never stored apart from them, and no method lets it go below zero. Amounts are
/// RON, rounded to 2 decimals as a dish's price. Clock-dependent entries receive their instant from the caller.
/// </summary>
public sealed class Wallet
{
    private readonly List<WalletEntry> _entries;

    private Wallet(Guid id, Guid studentId)
    {
        Id = id;
        StudentId = studentId;
        _entries = [];
    }

    public Guid Id { get; }

    public Guid StudentId { get; }

    /// <summary>Oldest first, in the order they were added.</summary>
    public IReadOnlyList<WalletEntry> Entries => _entries.AsReadOnly();

    public decimal Balance => _entries.Sum(entry => entry.Amount);

    /// <summary>An empty wallet for the student. A missing student is a bug in the caller, not an expected failure.</summary>
    public static Wallet Open(Guid studentId)
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("A wallet needs a student.", nameof(studentId));
        }

        return new Wallet(Guid.CreateVersion7(), studentId);
    }

    /// <summary>What the wallet has paid for the order so far: its charges less its refunds.</summary>
    public decimal ChargedFor(Guid orderId) => -_entries.Where(entry => entry.OrderId == orderId).Sum(entry => entry.Amount);

    /// <summary>Whether <see cref="Charge"/> would accept the amount: more than zero, and no more than the balance.</summary>
    public Result CanCharge(decimal amount)
    {
        var rounded = Round(amount);
        if (rounded <= 0)
        {
            return WalletErrors.InvalidAmount;
        }

        return rounded > Balance ? WalletErrors.InsufficientFunds(Balance, rounded) : Result.Success();
    }

    /// <summary>Pays for an order, or for the extra of a changed one. Refused when the balance would go below zero.</summary>
    public Result Charge(Guid orderId, decimal amount, DateTime nowUtc)
    {
        EnsureUtc(nowUtc);

        var allowed = CanCharge(amount);
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        _entries.Add(WalletEntry.ForOrder(WalletEntryKind.Charge, -Round(amount), orderId, NextSequence(orderId), nowUtc));
        return Result.Success();
    }

    /// <summary>Gives back part of an order's charge (a changed order that costs less); never more than was charged.</summary>
    public Result Refund(Guid orderId, decimal amount, DateTime nowUtc)
    {
        EnsureUtc(nowUtc);

        var rounded = Round(amount);
        if (rounded <= 0)
        {
            return WalletErrors.InvalidAmount;
        }

        if (rounded > ChargedFor(orderId))
        {
            return WalletErrors.RefundTooLarge;
        }

        _entries.Add(WalletEntry.ForOrder(WalletEntryKind.Refund, rounded, orderId, NextSequence(orderId), nowUtc));
        return Result.Success();
    }

    /// <summary>Gives back the whole of an order's charge (a cancelled order, D66); nothing when nothing was charged.</summary>
    public void RefundAll(Guid orderId, DateTime nowUtc)
    {
        EnsureUtc(nowUtc);

        var charged = ChargedFor(orderId);
        if (charged > 0)
        {
            _entries.Add(WalletEntry.ForOrder(WalletEntryKind.Refund, charged, orderId, NextSequence(orderId), nowUtc));
        }
    }

    /// <summary>
    /// Money paid in by <paramref name="byAccountId"/>. Only the amount's sign is checked here: each way of paying in has
    /// its own range (the counter's, the card's), checked by its handler.
    /// </summary>
    public Result TopUp(decimal amount, string reference, Guid byAccountId, DateTime nowUtc)
    {
        EnsureUtc(nowUtc);

        var rounded = Round(amount);
        if (rounded <= 0)
        {
            return WalletErrors.InvalidAmount;
        }

        if (string.IsNullOrWhiteSpace(reference))
        {
            return WalletErrors.ReferenceRequired;
        }

        _entries.Add(WalletEntry.ByStaff(WalletEntryKind.TopUp, rounded, reference.Trim(), byAccountId, nowUtc));
        return Result.Success();
    }

    /// <summary>
    /// Money paid by card on the provider's checkout page <paramref name="sessionId"/> (D67). One checkout is credited once:
    /// the same one again is <c>Wallet.CardTopUpAlreadyCredited</c> and changes nothing.
    /// </summary>
    public Result TopUpByCard(decimal amount, string sessionId, DateTime nowUtc)
    {
        EnsureUtc(nowUtc);

        var rounded = Round(amount);
        if (rounded <= 0)
        {
            return WalletErrors.InvalidAmount;
        }

        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return WalletErrors.ReferenceRequired;
        }

        var reference = $"card:{sessionId.Trim()}";
        if (_entries.Exists(entry => entry.Reference == reference))
        {
            return WalletErrors.CardTopUpAlreadyCredited;
        }

        _entries.Add(WalletEntry.ByCard(rounded, reference, nowUtc));
        return Result.Success();
    }

    /// <summary>The whole balance paid out in cash by <paramref name="byAccountId"/>, leaving the wallet at zero (D68).</summary>
    public Result PayOut(Guid byAccountId, DateTime nowUtc)
    {
        EnsureUtc(nowUtc);

        var balance = Balance;
        if (balance <= 0)
        {
            return WalletErrors.Empty;
        }

        _entries.Add(WalletEntry.ByStaff(WalletEntryKind.Payout, -balance, $"payout:{Guid.CreateVersion7()}", byAccountId, nowUtc));
        return Result.Success();
    }

    private static decimal Round(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    private int NextSequence(Guid orderId) => _entries.Count(entry => entry.OrderId == orderId) + 1;

    /// <summary>A local instant would be stored as if it were UTC: a bug in the caller, so an exception (as <c>Order</c>).</summary>
    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException($"Must be a UTC instant (Kind is {value.Kind}).", nameof(value));
        }
    }
}
