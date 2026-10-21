namespace CampusCanteen.Domain.MenuItems;

/// <summary>
/// Price of a dish. Rounded to 2 decimals away from zero, and greater than zero after rounding (R12, D18).
/// </summary>
public sealed record Price
{
    private Price(decimal amount) => Amount = amount;

    public decimal Amount { get; }

    public static Result<Price> Create(decimal amount)
    {
        // Round first: validating the raw input would let 0.004 through as a price of 0.00.
        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

        return rounded > 0
            ? new Price(rounded)
            : MenuItemErrors.InvalidPrice;
    }
}
