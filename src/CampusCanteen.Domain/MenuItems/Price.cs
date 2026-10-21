namespace CampusCanteen.Domain.MenuItems;

public sealed record Price
{
    public decimal Amount { get; }

    private Price(decimal amount) => Amount = amount;

    public static Result<Price> Create(decimal amount) =>
        amount > 0
            ? new Price(decimal.Round(amount, 2))
            : Error.Validation("MenuItem.InvalidPrice", "Price must be greater than zero.");
}
