using System.Globalization;

namespace CampusCanteen.Domain.Wallets;

public static class WalletErrors
{
    public static Error NotFound(Guid studentId) =>
        Error.NotFound("Wallet.NotFound", $"Student '{studentId}' has no wallet.");

    public static Error AlreadyExists(Guid studentId) =>
        Error.Conflict("Wallet.AlreadyExists", $"Student '{studentId}' already has a wallet.");

    public static Error InsufficientFunds(decimal balance, decimal amount) =>
        Error.BusinessRule(
            "Wallet.InsufficientFunds",
            string.Create(CultureInfo.InvariantCulture, $"The wallet holds {balance:0.00} RON; {amount:0.00} RON is needed."));

    public static Error InvalidAmount => Error.Validation("Wallet.InvalidAmount", "An amount must be greater than zero.");

    public static Error ReferenceRequired => Error.Validation("Wallet.ReferenceRequired", "A top-up needs a reference.");

    public static Error RefundTooLarge => Error.BusinessRule("Wallet.RefundTooLarge", "A refund cannot be more than the order's charge.");

    public static Error Empty => Error.BusinessRule("Wallet.Empty", "The wallet holds nothing to pay out.");

    public static Error InvalidTopUp(decimal min, decimal max) =>
        Error.Validation(
            "Wallet.InvalidTopUp",
            string.Create(CultureInfo.InvariantCulture, $"A top-up is {min:0.00} to {max:0.00} RON, with at most 2 decimals."));

    public static Error CardTopUpAlreadyCredited =>
        Error.Conflict("Wallet.CardTopUpAlreadyCredited", "This card payment is already in the wallet.");

    public static Error InvalidPage => Error.Validation("Wallet.InvalidPage", "'page' must be 1 or more.");
}
