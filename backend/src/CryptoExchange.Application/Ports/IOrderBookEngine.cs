using CryptoExchange.Domain.Orders.Matching;

namespace CryptoExchange.Application.Ports;

public interface IOrderBookEngine
{
    Task<IDisposable> AcquireSymbolLockAsync(string symbol, CancellationToken cancellationToken = default);

    OrderBook GetOrCreateOrderBook(string symbol, decimal initialPrice);

    bool TryGetOrderBook(string symbol, out OrderBook? orderBook);

    IReadOnlyCollection<string> GetSymbols();
}
