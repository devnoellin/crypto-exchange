using Microsoft.EntityFrameworkCore;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;

namespace CryptoExchange.Infrastructure.Persistence.Repositories;

public sealed class MarketRepository : IMarketRepository
{
    private readonly ExchangeDbContext _dbContext;

    public MarketRepository(ExchangeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TradingPair>> GetActivePairsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.TradingPairs
            .AsNoTracking()
            .Where(pair => pair.IsActive)
            .OrderBy(pair => pair.Symbol)
            .ToListAsync(cancellationToken);
    }

    public Task<TradingPair?> FindPairAsync(string symbol, CancellationToken cancellationToken = default)
    {
        return _dbContext.TradingPairs
            .AsNoTracking()
            .FirstOrDefaultAsync(pair => pair.Symbol == symbol, cancellationToken);
    }

    public async Task<IReadOnlyList<Trade>> GetRecentTradesAsync(
        string symbol,
        int limit,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Trades
            .AsNoTracking()
            .Where(trade => trade.Symbol == symbol)
            .OrderByDescending(trade => trade.ExecutedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Trade>> GetTradesSinceAsync(
        DateTimeOffset sinceUtc,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Trades
            .AsNoTracking()
            .Where(trade => trade.ExecutedAt >= sinceUtc)
            .OrderBy(trade => trade.ExecutedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Trade>> GetUserTradesAsync(
        Guid accountId,
        string? symbol,
        int limit,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Trade> query = _dbContext.Trades
            .AsNoTracking()
            .Where(trade => trade.BuyerAccountId == accountId || trade.SellerAccountId == accountId);

        if (!string.IsNullOrWhiteSpace(symbol))
        {
            string normalized = symbol.Trim().ToUpperInvariant();
            query = query.Where(trade => trade.Symbol == normalized);
        }

        return await query
            .OrderByDescending(trade => trade.ExecutedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task AddTradesAsync(IEnumerable<Trade> trades, CancellationToken cancellationToken = default)
    {
        await _dbContext.Trades.AddRangeAsync(trades, cancellationToken);
    }

    public async Task<IReadOnlyList<Kline>> GetKlinesAsync(
        string symbol,
        string interval,
        int limit,
        CancellationToken cancellationToken = default)
    {
        List<Kline> latest = await _dbContext.Klines
            .AsNoTracking()
            .Where(kline => kline.Symbol == symbol && kline.Interval == interval)
            .OrderByDescending(kline => kline.OpenTimeUnix)
            .Take(limit)
            .ToListAsync(cancellationToken);

        latest.Reverse();

        return latest;
    }

    public async Task<List<Kline>> UpsertKlinesForTradesAsync(
        string symbol,
        IReadOnlyList<Trade> trades,
        CancellationToken cancellationToken = default)
    {
        List<Kline> touchedKlines = [];

        if (trades.Count == 0)
        {
            return touchedKlines;
        }

        foreach (string interval in Kline.SupportedIntervals)
        {
            Dictionary<long, Kline> bucketMap = [];

            foreach (Trade trade in trades)
            {
                long openTime = Kline.GetBucketOpenTimeUnix(trade.ExecutedAt, interval);

                if (!bucketMap.TryGetValue(openTime, out Kline? kline))
                {
                    kline = await _dbContext.Klines.FirstOrDefaultAsync(
                        existing =>
                            existing.Symbol == symbol &&
                            existing.Interval == interval &&
                            existing.OpenTimeUnix == openTime,
                        cancellationToken);

                    if (kline is null)
                    {
                        kline = Kline.Create(
                            symbol,
                            interval,
                            openTime,
                            trade.Price,
                            trade.Price,
                            trade.Price,
                            trade.Price,
                            trade.Quantity);
                        await _dbContext.Klines.AddAsync(kline, cancellationToken);
                    }
                    else
                    {
                        kline.UpdateWithTrade(trade.Price, trade.Quantity);
                    }

                    bucketMap[openTime] = kline;
                }
                else
                {
                    kline.UpdateWithTrade(trade.Price, trade.Quantity);
                }
            }

            touchedKlines.AddRange(bucketMap.Values);
        }

        return touchedKlines;
    }
}
