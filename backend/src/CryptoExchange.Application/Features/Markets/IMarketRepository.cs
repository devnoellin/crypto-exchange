using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;

namespace CryptoExchange.Application.Features.Markets;

public interface IMarketRepository
{
    Task<IReadOnlyList<TradingPair>> GetActivePairsAsync(CancellationToken cancellationToken = default);

    Task<TradingPair?> FindPairAsync(string symbol, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Trade>> GetRecentTradesAsync(
        string symbol,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Trade>> GetTradesSinceAsync(
        DateTimeOffset sinceUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Trade>> GetUserTradesAsync(
        Guid accountId,
        string? symbol,
        int limit,
        CancellationToken cancellationToken = default);

    Task AddTradesAsync(IEnumerable<Trade> trades, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Kline>> GetKlinesAsync(
        string symbol,
        string interval,
        int limit,
        CancellationToken cancellationToken = default);

    Task<List<Kline>> UpsertKlinesForTradesAsync(
        string symbol,
        IReadOnlyList<Trade> trades,
        CancellationToken cancellationToken = default);
}
