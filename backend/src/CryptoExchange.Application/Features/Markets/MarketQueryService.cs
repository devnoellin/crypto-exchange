using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Orders.Matching;

namespace CryptoExchange.Application.Features.Markets;

public sealed class MarketQueryService
{
    private readonly IMarketRepository _marketRepository;
    private readonly IOrderBookEngine _orderBookEngine;
    private readonly TimeProvider _timeProvider;

    public MarketQueryService(
        IMarketRepository marketRepository,
        IOrderBookEngine orderBookEngine,
        TimeProvider timeProvider)
    {
        _marketRepository = marketRepository;
        _orderBookEngine = orderBookEngine;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<TickerDto>> GetTickersAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TradingPair> pairs = await _marketRepository.GetActivePairsAsync(cancellationToken);
        DateTimeOffset windowStart = _timeProvider.GetUtcNow().AddHours(-24);
        IReadOnlyList<Trade> recentTrades = await _marketRepository.GetTradesSinceAsync(windowStart, cancellationToken);

        Dictionary<string, List<Trade>> tradesBySymbol = recentTrades
            .GroupBy(trade => trade.Symbol)
            .ToDictionary(group => group.Key, group => group.OrderBy(item => item.ExecutedAt).ToList());

        List<TickerDto> tickers = [];

        foreach (TradingPair pair in pairs)
        {
            tradesBySymbol.TryGetValue(pair.Symbol, out List<Trade>? symbolTrades);
            tickers.Add(BuildTickerDto(pair, symbolTrades ?? []));
        }

        return tickers;
    }

    public async Task<TickerDto> GetTickerAsync(string symbol, CancellationToken cancellationToken = default)
    {
        string normalizedSymbol = symbol.Trim().ToUpperInvariant();
        TradingPair? pair = await _marketRepository.FindPairAsync(normalizedSymbol, cancellationToken);

        if (pair is null)
        {
            throw new DomainException(ErrorCodes.SymbolNotFound, $"找不到交易對：{normalizedSymbol}", 404);
        }

        DateTimeOffset windowStart = _timeProvider.GetUtcNow().AddHours(-24);
        IReadOnlyList<Trade> allRecent = await _marketRepository.GetTradesSinceAsync(windowStart, cancellationToken);
        List<Trade> symbolTrades = allRecent
            .Where(trade => trade.Symbol == normalizedSymbol)
            .OrderBy(trade => trade.ExecutedAt)
            .ToList();

        return BuildTickerDto(pair, symbolTrades);
    }

    public async Task<OrderBookDto> GetOrderBookAsync(
        string symbol,
        int depth = 15,
        CancellationToken cancellationToken = default)
    {
        string normalizedSymbol = symbol.Trim().ToUpperInvariant();
        TradingPair? pair = await _marketRepository.FindPairAsync(normalizedSymbol, cancellationToken);

        if (pair is null)
        {
            throw new DomainException(ErrorCodes.SymbolNotFound, $"找不到交易對：{normalizedSymbol}", 404);
        }

        int clampedDepth = Math.Clamp(depth, 5, 50);
        using IDisposable symbolLock = await _orderBookEngine.AcquireSymbolLockAsync(normalizedSymbol, cancellationToken);
        OrderBook orderBook = _orderBookEngine.GetOrCreateOrderBook(normalizedSymbol, pair.InitialPrice);
        OrderBookSnapshot snapshot = orderBook.GetSnapshot(clampedDepth);

        return MapOrderBookDto(snapshot);
    }

    public async Task<IReadOnlyList<MarketTradeDto>> GetRecentTradesAsync(
        string symbol,
        int limit = 40,
        CancellationToken cancellationToken = default)
    {
        string normalizedSymbol = symbol.Trim().ToUpperInvariant();
        int clampedLimit = Math.Clamp(limit, 1, 100);
        IReadOnlyList<Trade> trades = await _marketRepository.GetRecentTradesAsync(normalizedSymbol, clampedLimit, cancellationToken);

        return trades.Select(MapMarketTradeDto).ToList();
    }

    public async Task<IReadOnlyList<KlineDto>> GetKlinesAsync(
        string symbol,
        string interval = "1m",
        int limit = 200,
        CancellationToken cancellationToken = default)
    {
        string normalizedSymbol = symbol.Trim().ToUpperInvariant();
        string normalizedInterval = Kline.SupportedIntervals.Contains(interval) ? interval : "1m";
        int clampedLimit = Math.Clamp(limit, 10, 500);

        IReadOnlyList<Kline> klines = await _marketRepository.GetKlinesAsync(
            normalizedSymbol,
            normalizedInterval,
            clampedLimit,
            cancellationToken);

        return klines
            .Select(kline => new KlineDto(kline.OpenTimeUnix, kline.Open, kline.High, kline.Low, kline.Close, kline.Volume))
            .ToList();
    }

    public TickerDto BuildTickerDto(TradingPair pair, IReadOnlyList<Trade> trades24h)
    {
        decimal lastPrice = pair.InitialPrice;

        if (_orderBookEngine.TryGetOrderBook(pair.Symbol, out OrderBook? orderBook) && orderBook is not null)
        {
            lastPrice = orderBook.LastPrice;
        }

        if (trades24h.Count == 0)
        {
            return new TickerDto(
                pair.Symbol,
                pair.BaseAsset,
                pair.QuoteAsset,
                lastPrice,
                0m,
                0m,
                lastPrice,
                lastPrice,
                0m,
                0m,
                pair.PricePrecision,
                pair.QuantityPrecision,
                pair.MinOrderQuantity);
        }

        decimal openPrice = trades24h[0].Price;
        decimal latestTradePrice = trades24h[^1].Price;
        decimal high24h = trades24h.Max(trade => trade.Price);
        decimal low24h = trades24h.Min(trade => trade.Price);
        decimal volume24h = trades24h.Sum(trade => trade.Quantity);
        decimal quoteVolume24h = trades24h.Sum(trade => trade.Price * trade.Quantity);

        decimal effectiveLastPrice = latestTradePrice > 0m ? latestTradePrice : lastPrice;
        decimal priceChange = effectiveLastPrice - openPrice;
        decimal changePercent = openPrice > 0m
            ? Math.Round((priceChange / openPrice) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        return new TickerDto(
            pair.Symbol,
            pair.BaseAsset,
            pair.QuoteAsset,
            pair.RoundPrice(effectiveLastPrice),
            pair.RoundPrice(priceChange),
            changePercent,
            pair.RoundPrice(high24h),
            pair.RoundPrice(low24h),
            pair.RoundQuantity(volume24h),
            Math.Round(quoteVolume24h, 2, MidpointRounding.AwayFromZero),
            pair.PricePrecision,
            pair.QuantityPrecision,
            pair.MinOrderQuantity);
    }

    public static OrderBookDto MapOrderBookDto(OrderBookSnapshot snapshot)
    {
        List<OrderBookLevelDto> asks = snapshot.Asks
            .Select(level => new OrderBookLevelDto(level.Price, level.Quantity, level.Total))
            .ToList();

        List<OrderBookLevelDto> bids = snapshot.Bids
            .Select(level => new OrderBookLevelDto(level.Price, level.Quantity, level.Total))
            .ToList();

        return new OrderBookDto(snapshot.Symbol, asks, bids, snapshot.LastPrice, snapshot.UpdatedAt);
    }

    public static MarketTradeDto MapMarketTradeDto(Trade trade)
    {
        return new MarketTradeDto(
            trade.Id,
            trade.Symbol,
            trade.Price,
            trade.Quantity,
            trade.TakerSide.ToString(),
            trade.ExecutedAt);
    }
}
