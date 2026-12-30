namespace CryptoExchange.Domain.Orders;

public enum OrderStatus
{
    Open = 1,
    PartiallyFilled = 2,
    Filled = 3,
    Cancelled = 4,
    PendingTrigger = 5
}
