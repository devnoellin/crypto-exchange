using System.Collections.Concurrent;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Orders.Matching;

namespace CryptoExchange.Infrastructure.Matching;

public sealed class InMemoryOrderBookEngine : IOrderBookEngine
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _symbolLocks =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly ConcurrentDictionary<string, OrderBook> _orderBooks =
        new(StringComparer.OrdinalIgnoreCase);

    public async Task<IDisposable> AcquireSymbolLockAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        string normalized = symbol.Trim().ToUpperInvariant();
        SemaphoreSlim semaphore = _symbolLocks.GetOrAdd(normalized, _ => new SemaphoreSlim(1, 1));

        await semaphore.WaitAsync(cancellationToken);

        return new SemaphoreReleaser(semaphore);
    }

    public OrderBook GetOrCreateOrderBook(string symbol, decimal initialPrice)
    {
        string normalized = symbol.Trim().ToUpperInvariant();

        return _orderBooks.GetOrAdd(normalized, key => new OrderBook(key, initialPrice));
    }

    public bool TryGetOrderBook(string symbol, out OrderBook? orderBook)
    {
        string normalized = symbol.Trim().ToUpperInvariant();

        return _orderBooks.TryGetValue(normalized, out orderBook);
    }

    public IReadOnlyCollection<string> GetSymbols()
    {
        return _orderBooks.Keys.ToList();
    }

    private sealed class SemaphoreReleaser : IDisposable
    {
        private readonly SemaphoreSlim _semaphore;
        private bool _isDisposed;

        public SemaphoreReleaser(SemaphoreSlim semaphore)
        {
            _semaphore = semaphore;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _semaphore.Release();
        }
    }
}
