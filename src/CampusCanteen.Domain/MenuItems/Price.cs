namespace CampusCanteen.Domain.MenuItems;

/// <summary>Price of a dish. Always greater than zero, rounded to 2 decimals (R12).</summary>
public sealed record Price
{
    private Price(decimal amount) => Amount = amount;

    public decimal Amount { get; }

    public static Result<Price> Create(decimal amount) =>
        amount > 0
            ? new Price(decimal.Round(amount, 2))
            : MenuItemErrors.InvalidPrice;
}
