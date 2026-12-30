namespace CryptoExchange.Domain.Orders.Matching;

public sealed record OrderBookEntry(
    Guid OrderId,
    Guid AccountId,
    OrderSide Side,
    decimal Price,
    decimal RemainingQuantity,
    long SequenceNumber);

public sealed record MatchExecution(
    Guid MakerOrderId,
    Guid MakerAccountId,
    decimal ExecutionPrice,
    decimal Quantity);

public sealed record MatchPlan(
    IReadOnlyList<MatchExecution> Executions,
    decimal RemainingQuantity,
    bool ShouldRestOnBook);

public sealed record OrderBookPriceLevel(
    decimal Price,
    decimal Quantity,
    decimal Total);

public sealed record OrderBookSnapshot(
    string Symbol,
    IReadOnlyList<OrderBookPriceLevel> Asks,
    IReadOnlyList<OrderBookPriceLevel> Bids,
    decimal LastPrice,
    DateTimeOffset UpdatedAt);

public sealed record OrderBookMemento(
    IReadOnlyList<OrderBookEntry> Entries,
    decimal LastPrice,
    long NextSequenceNumber);
