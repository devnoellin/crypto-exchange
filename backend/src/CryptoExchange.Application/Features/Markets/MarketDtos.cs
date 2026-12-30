namespace CryptoExchange.Application.Features.Markets;

public sealed record TickerDto(
    string Symbol,
    string BaseAsset,
    string QuoteAsset,
    decimal LastPrice,
    decimal PriceChange24h,
    decimal PriceChangePercent24h,
    decimal High24h,
    decimal Low24h,
    decimal Volume24h,
    decimal QuoteVolume24h,
    int PricePrecision,
    int QuantityPrecision,
    decimal MinOrderQuantity);

public sealed record OrderBookLevelDto(decimal Price, decimal Quantity, decimal Total);

public sealed record OrderBookDto(
    string Symbol,
    IReadOnlyList<OrderBookLevelDto> Asks,
    IReadOnlyList<OrderBookLevelDto> Bids,
    decimal LastPrice,
    DateTimeOffset UpdatedAt);

public sealed record MarketTradeDto(
    Guid Id,
    string Symbol,
    decimal Price,
    decimal Quantity,
    string Side,
    DateTimeOffset ExecutedAt);

public sealed record KlineDto(
    long Time,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    decimal Volume);

public sealed record KlineUpdateDto(
    string Symbol,
    string Interval,
    KlineDto Kline);
