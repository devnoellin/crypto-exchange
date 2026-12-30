using Microsoft.Extensions.Logging.Abstractions;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Alerts;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Orders;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Orders.Matching;
using CryptoExchange.Domain.Wallets;
using Xunit;

namespace CryptoExchange.Domain.Tests;

public sealed class OrderCommandServiceTests
{
    [Fact]
    public async Task PlaceOrderAsync_WithDuplicateClientOrderId_ShouldReturnExistingOrderWithoutDebitingWallet()
    {
        Guid accountId = Guid.NewGuid();
        TradingPair pair = TradingPair.Create("BTC_USDT", "BTC", "USDT", 96_000m, 2, 5, 0.0001m);
        Order existing = Order.CreateLimit(accountId, "BTC_USDT", OrderSide.Buy, 95_000m, 0.01m, "idem-key-001");

        FakeUnitOfWork uow = new();
        FakeMarketRepo marketRepo = new(pair);
        FakeOrderRepo orderRepo = new(existing);
        FakeWalletRepo walletRepo = new(accountId, 100_000m, 1m);
        FakeOrderBookEngine bookEngine = new();
        FakeBroadcaster broadcaster = new();

        OrderCommandService service = CreateService(marketRepo, orderRepo, walletRepo, bookEngine, uow, broadcaster);

        OrderDto result = await service.PlaceOrderAsync(
            accountId,
            new PlaceOrderRequest("BTC_USDT", "Buy", "Limit", 95_000m, null, 0.01m, "idem-key-001"),
            shouldBroadcast: false);

        Assert.Equal(existing.Id, result.Id);
        Assert.Equal(0, uow.CommitCount);
        Assert.Equal(100_000m, walletRepo.GetWallet(accountId, "USDT").Available);
    }

    [Fact]
    public async Task PlaceOrderAsync_WhenOptimisticLockConflictsOnce_ShouldRollbackAndRetrySuccessfully()
    {
        Guid accountId = Guid.NewGuid();
        TradingPair pair = TradingPair.Create("BTC_USDT", "BTC", "USDT", 96_000m, 2, 5, 0.0001m);

        FakeUnitOfWork uow = new(failuresBeforeSuccess: 1);
        FakeMarketRepo marketRepo = new(pair);
        FakeOrderRepo orderRepo = new();
        FakeWalletRepo walletRepo = new(accountId, 100_000m, 1m);
        FakeOrderBookEngine bookEngine = new();
        FakeBroadcaster broadcaster = new();

        OrderCommandService service = CreateService(marketRepo, orderRepo, walletRepo, bookEngine, uow, broadcaster);

        OrderDto placed = await service.PlaceOrderAsync(
            accountId,
            new PlaceOrderRequest("BTC_USDT", "Buy", "Limit", 95_000m, null, 0.1m, null),
            shouldBroadcast: false);

        Assert.Equal("Open", placed.Status);
        Assert.Equal(1, uow.RollbackCount);
        Assert.Equal(1, uow.CommitCount);
        // 僅於成功那一次被凍結 9,500 USDT（不可重複扣款）
        Assert.Equal(90_500m, walletRepo.GetWallet(accountId, "USDT").Available);
        Assert.Equal(9_500m, walletRepo.GetWallet(accountId, "USDT").Locked);
    }

    [Fact]
    public async Task PlaceOrderAsync_WhenConcurrencyConflictExceedsMaxRetries_ShouldThrow409AndRestoreOrderBook()
    {
        Guid accountId = Guid.NewGuid();
        TradingPair pair = TradingPair.Create("BTC_USDT", "BTC", "USDT", 96_000m, 2, 5, 0.0001m);

        FakeUnitOfWork uow = new(failuresBeforeSuccess: 10);
        FakeMarketRepo marketRepo = new(pair);
        FakeOrderRepo orderRepo = new();
        FakeWalletRepo walletRepo = new(accountId, 100_000m, 1m);
        uow.OnRollback = walletRepo.RollbackUncommitted;
        FakeOrderBookEngine bookEngine = new();
        FakeBroadcaster broadcaster = new();

        OrderCommandService service = CreateService(marketRepo, orderRepo, walletRepo, bookEngine, uow, broadcaster);

        DomainException ex = await Assert.ThrowsAsync<DomainException>(() =>
            service.PlaceOrderAsync(
                accountId,
                new PlaceOrderRequest("BTC_USDT", "Buy", "Limit", 95_000m, null, 0.1m, null),
                shouldBroadcast: false));

        Assert.Equal(ErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Equal(409, ex.HttpStatusCode);
        Assert.Equal(3, uow.RollbackCount);
        Assert.Equal(0, uow.CommitCount);
        Assert.Equal(100_000m, walletRepo.GetWallet(accountId, "USDT").Available);
    }

    private static OrderCommandService CreateService(
        IMarketRepository marketRepo,
        IOrderRepository orderRepo,
        IWalletRepository walletRepo,
        IOrderBookEngine bookEngine,
        IUnitOfWork uow,
        IMarketBroadcaster broadcaster)
    {
        MarketQueryService marketQueryService = new(marketRepo, bookEngine, TimeProvider.System);
        WalletService walletService = new(walletRepo, marketRepo, bookEngine, uow, broadcaster, TimeProvider.System);
        OrderSettlementCoordinator coordinator = new(broadcaster, marketQueryService, walletService);

        return new OrderCommandService(
            marketRepo,
            orderRepo,
            walletRepo,
            bookEngine,
            uow,
            coordinator,
            TimeProvider.System,
            NullLogger<OrderCommandService>.Instance);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        private int _remainingFailures;

        public FakeUnitOfWork(int failuresBeforeSuccess = 0)
        {
            _remainingFailures = failuresBeforeSuccess;
        }

        public int CommitCount { get; private set; }
        public int RollbackCount { get; private set; }
        public Action? OnRollback { get; set; }

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (_remainingFailures > 0)
            {
                _remainingFailures -= 1;
                throw new ConcurrencyConflictException("Simulated optimistic lock conflict");
            }

            return Task.FromResult(1);
        }

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            CommitCount += 1;

            return Task.CompletedTask;
        }

        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            RollbackCount += 1;
            OnRollback?.Invoke();

            return Task.CompletedTask;
        }

        public void ClearChangeTracker()
        {
            OnRollback?.Invoke();
        }
    }

    private sealed class FakeMarketRepo : IMarketRepository
    {
        private readonly TradingPair _pair;

        public FakeMarketRepo(TradingPair pair)
        {
            _pair = pair;
        }

        public Task<IReadOnlyList<TradingPair>> GetActivePairsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TradingPair>>([_pair]);

        public Task<TradingPair?> FindPairAsync(string symbol, CancellationToken cancellationToken = default) =>
            Task.FromResult(symbol == _pair.Symbol ? _pair : null);

        public Task<IReadOnlyList<Trade>> GetRecentTradesAsync(string symbol, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Trade>>([]);

        public Task<IReadOnlyList<Trade>> GetTradesSinceAsync(DateTimeOffset sinceUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Trade>>([]);

        public Task<IReadOnlyList<Trade>> GetUserTradesAsync(Guid accountId, string? symbol, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Trade>>([]);

        public Task AddTradesAsync(IEnumerable<Trade> trades, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<IReadOnlyList<Kline>> GetKlinesAsync(string symbol, string interval, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Kline>>([]);

        public Task<List<Kline>> UpsertKlinesForTradesAsync(string symbol, IReadOnlyList<Trade> trades, CancellationToken cancellationToken = default) =>
            Task.FromResult<List<Kline>>([]);
    }

    private sealed class FakeOrderRepo : IOrderRepository
    {
        private readonly Order? _existingClientOrder;

        public FakeOrderRepo(Order? existingClientOrder = null)
        {
            _existingClientOrder = existingClientOrder;
        }

        public Task<Order?> FindByIdForUpdateAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Order?>(null);

        public Task<Dictionary<Guid, Order>> LockAndGetByIdsAsync(IEnumerable<Guid> orderIds, CancellationToken cancellationToken = default) =>
            Task.FromResult(new Dictionary<Guid, Order>());

        public Task<Order?> FindByClientOrderIdAsync(Guid accountId, string clientOrderId, CancellationToken cancellationToken = default)
        {
            Order? matched = _existingClientOrder is not null &&
                             _existingClientOrder.AccountId == accountId &&
                             _existingClientOrder.ClientOrderId == clientOrderId
                ? _existingClientOrder
                : null;

            return Task.FromResult(matched);
        }

        public Task<IReadOnlyList<Order>> GetOpenOrdersAsync(Guid accountId, string? symbol, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Order>>([]);

        public Task<IReadOnlyList<Order>> GetOrderHistoryAsync(Guid accountId, string? symbol, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Order>>([]);

        public Task<IReadOnlyList<Order>> GetAllActiveOrdersAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Order>>([]);

        public Task<IReadOnlyList<Order>> GetPendingTriggerOrdersBySymbolAsync(string symbol, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Order>>([]);

        public Task AddAsync(Order order, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeWalletRepo : IWalletRepository
    {
        private readonly Dictionary<(Guid, string), (decimal InitialAvailable, WalletBalance Current)> _wallets = [];

        public FakeWalletRepo(Guid accountId, decimal usdt, decimal btc)
        {
            _wallets[(accountId, "USDT")] = (usdt, WalletBalance.Create(accountId, "USDT", usdt));
            _wallets[(accountId, "BTC")] = (btc, WalletBalance.Create(accountId, "BTC", btc));
        }

        public WalletBalance GetWallet(Guid accountId, string asset) => _wallets[(accountId, asset)].Current;

        public void RollbackUncommitted()
        {
            foreach ((Guid, string) key in _wallets.Keys.ToList())
            {
                decimal initial = _wallets[key].InitialAvailable;
                _wallets[key] = (initial, WalletBalance.Create(key.Item1, key.Item2, initial));
            }
        }

        public Task<IReadOnlyList<WalletBalance>> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WalletBalance>>(_wallets.Values.Select(v => v.Current).ToList());

        public Task<Dictionary<(Guid AccountId, string Asset), WalletBalance>> LockAndGetBalancesAsync(
            IEnumerable<WalletLockKey> lockKeys,
            CancellationToken cancellationToken = default)
        {
            Dictionary<(Guid, string), WalletBalance> result = [];
            foreach (WalletLockKey key in lockKeys)
            {
                // 模擬每次新交易從資料庫重新讀取未污染快照（若先前 Rollback 則不會殘留未提交凍結）
                if (_wallets.TryGetValue((key.AccountId, key.Asset), out (decimal InitialAvailable, WalletBalance Current) entry))
                {
                    WalletBalance fresh = WalletBalance.Create(key.AccountId, key.Asset, entry.InitialAvailable);
                    _wallets[(key.AccountId, key.Asset)] = (entry.InitialAvailable, fresh);
                    result[(key.AccountId, key.Asset)] = fresh;
                }
            }

            return Task.FromResult(result);
        }

        public Task AddRangeAsync(IEnumerable<WalletBalance> balances, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddLedgerRangeAsync(IEnumerable<WalletLedger> ledgers, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<WalletLedger>> GetLedgersAsync(Guid accountId, string? asset, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WalletLedger>>([]);
    }

    private sealed class FakeOrderBookEngine : IOrderBookEngine
    {
        private readonly Dictionary<string, OrderBook> _books = [];

        public Task<IDisposable> AcquireSymbolLockAsync(string symbol, CancellationToken cancellationToken = default) =>
            Task.FromResult<IDisposable>(new NoopDisposable());

        public OrderBook GetOrCreateOrderBook(string symbol, decimal initialPrice)
        {
            if (!_books.TryGetValue(symbol, out OrderBook? book))
            {
                book = new OrderBook(symbol, initialPrice);
                _books[symbol] = book;
            }

            return book;
        }

        public bool TryGetOrderBook(string symbol, out OrderBook? orderBook) => _books.TryGetValue(symbol, out orderBook);
        public IReadOnlyCollection<string> GetSymbols() => _books.Keys.ToList();

        private sealed class NoopDisposable : IDisposable
        {
            public void Dispose() { }
        }
    }

    private sealed class FakeBroadcaster : IMarketBroadcaster
    {
        public Task BroadcastTickerAsync(TickerDto ticker, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task BroadcastOrderBookAsync(OrderBookDto orderBook, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task BroadcastTradeAsync(MarketTradeDto trade, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task BroadcastKlineAsync(KlineUpdateDto klineUpdate, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task NotifyUserOrderAsync(Guid accountId, OrderDto order, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task NotifyUserBalancesAsync(Guid accountId, IReadOnlyList<WalletBalanceDto> balances, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task NotifyPriceAlertTriggeredAsync(Guid accountId, PriceAlertDto alert, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
