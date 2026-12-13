namespace CampusCanteen.Domain.Orders;

/// <summary>How an order is paid (D66), chosen when it is placed and never changed. Stored as a number: never renumber a value.</summary>
public enum OrderPayment
{
    /// <summary>Paid in cash when it is picked up; a request that names no method means this one.</summary>
    AtCounter = 0,

    /// <summary>Charged from the student's prepaid wallet when it is placed.</summary>
    Wallet = 1,
}
