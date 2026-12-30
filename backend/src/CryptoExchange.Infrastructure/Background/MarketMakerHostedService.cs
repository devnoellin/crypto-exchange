using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using CryptoExchange.Application.Features.Alerts;
using CryptoExchange.Application.Features.GridBots;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Orders;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Orders.Matching;
using CryptoExchange.Infrastructure.Seeding;

namespace CryptoExchange.Infrastructure.Background;

/// <summary>
/// 背景模擬造市商 Bot：
/// 定期在 5 個交易對維持多層次買賣深度（Order Book），並透過真實 OrderExecutionService 產生模擬成交，
/// 讓盤口、最新成交、24h 行情與 K 線持續即時跳動，且能自然與使用者的限價/市價單撮合。
/// </summary>
public sealed partial class MarketMakerHostedService : BackgroundService
{
    private const int TargetLevelsPerSide = 20;
    private const int TickIntervalMs = 1500;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOrderBookEngine _orderBookEngine;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MarketMakerHostedService> _logger;
    private readonly Random _random = new();
    private int _roundRobinIndex;

    public MarketMakerHostedService(
        IServiceScopeFactory scopeFactory,
        IOrderBookEngine orderBookEngine,
        TimeProvider timeProvider,
        ILogger<MarketMakerHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _orderBookEngine = orderBookEngine;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // 等待資料庫初始化完成
        await Task.Delay(TimeSpan.FromSeconds(2), _timeProvider, stoppingToken);

        await SeedInitialOrderBooksAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunSingleMarketTickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogMarketTickWarning(_logger, ex);
            }

            await Task.Delay(TimeSpan.FromMilliseconds(TickIntervalMs), _timeProvider, stoppingToken);
        }
    }

    private async Task SeedInitialOrderBooksAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();
        IMarketRepository marketRepository = scope.ServiceProvider.GetRequiredService<IMarketRepository>();
        OrderCommandService orderService = scope.ServiceProvider.GetRequiredService<OrderCommandService>();

        IReadOnlyList<TradingPair> pairs = await marketRepository.GetActivePairsAsync(cancellationToken);

        foreach (TradingPair pair in pairs)
        {
            OrderBook orderBook = _orderBookEngine.GetOrCreateOrderBook(pair.Symbol, pair.InitialPrice);
            OrderBookSnapshot snapshot = orderBook.GetSnapshot(TargetLevelsPerSide);

            if (snapshot.Asks.Count >= 6 && snapshot.Bids.Count >= 6)
            {
                continue;
            }

            await ReplenishLiquidityAsync(pair, orderBook.LastPrice, orderService, shouldBroadcast: false, cancellationToken);
        }

        LogInitialOrderBooksSeeded(_logger);
    }

    private async Task RunSingleMarketTickAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();
        IMarketRepository marketRepository = scope.ServiceProvider.GetRequiredService<IMarketRepository>();
        OrderCommandService orderService = scope.ServiceProvider.GetRequiredService<OrderCommandService>();

        IReadOnlyList<TradingPair> pairs = await marketRepository.GetActivePairsAsync(cancellationToken);

        if (pairs.Count == 0)
        {
            return;
        }

        TradingPair activePair = pairs[_roundRobinIndex % pairs.Count];
        _roundRobinIndex += 1;

        OrderBook orderBook = _orderBookEngine.GetOrCreateOrderBook(activePair.Symbol, activePair.InitialPrice);
        decimal currentPrice = orderBook.LastPrice;

        // 幾何隨機遊走 + 輕微均值回歸，避免價格飄離基準太遠
        decimal reversion = (activePair.InitialPrice - currentPrice) * 0.008m;
        decimal noise = currentPrice * (decimal)((_random.NextDouble() - 0.5) * 0.0018);
        decimal nextMidPrice = activePair.RoundPrice(
            Math.Max(activePair.InitialPrice * 0.5m, currentPrice + reversion + noise));

        // 1. 清理造市商過多舊掛單，維持盤口整潔

        await PruneExcessMakerOrdersAsync(activePair, orderBook, orderService, cancellationToken);

        // 2. 依新中價補掛買賣盤口深度
        await ReplenishLiquidityAsync(activePair, nextMidPrice, orderService, shouldBroadcast: false, cancellationToken);

        // 3. 透過系統 Taker 觸發一筆小額真實成交，驅動最新成交、K 線、24h Ticker 與盤口廣播
        OrderSide takerSide = _random.Next(2) == 0 ? OrderSide.Buy : OrderSide.Sell;
        decimal tradeQuantity = EstimateOrderQuantity(activePair, scaleFactor: 0.25m);

        await orderService.PlaceOrderAsync(
            SystemAccounts.MarketTakerAccountId,
            new PlaceOrderRequest(
                activePair.Symbol,
                takerSide.ToString(),
                OrderType.Market.ToString(),
                null,
                null,
                tradeQuantity,
                null),
            shouldBroadcast: true,
            cancellationToken);

        // 4. 觸發該交易對的止盈止損單（Stop-Limit）、區間量化策略與價格警報
        await EvaluatePostTickAutomationsAsync(scope.ServiceProvider, activePair.Symbol, orderBook.LastPrice, orderService, cancellationToken);
    }

    private static async Task EvaluatePostTickAutomationsAsync(
        IServiceProvider serviceProvider,
        string symbol,
        decimal latestPrice,
        OrderCommandService orderService,
        CancellationToken cancellationToken)
    {
        await orderService.EvaluatePendingStopOrdersAsync(symbol, latestPrice, cancellationToken);

        GridBotService gridBotService = serviceProvider.GetRequiredService<GridBotService>();

        await gridBotService.EvaluateRunningBotsAsync(symbol, latestPrice, cancellationToken);

        PriceAlertService alertService = serviceProvider.GetRequiredService<PriceAlertService>();

        await alertService.EvaluateAlertsAsync(symbol, latestPrice, cancellationToken);
    }

    private async Task ReplenishLiquidityAsync(
        TradingPair pair,
        decimal midPrice,
        OrderCommandService orderService,
        bool shouldBroadcast,
        CancellationToken cancellationToken)
    {
        decimal tickStep = ComputeTickStep(pair, midPrice);

        for (int level = 1; level <= TargetLevelsPerSide; level++)
        {
            decimal askPrice = pair.RoundPrice(midPrice + (tickStep * level));
            decimal bidPrice = pair.RoundPrice(Math.Max(tickStep, midPrice - (tickStep * level)));

            decimal askQty = EstimateOrderQuantity(pair, scaleFactor: 0.6m + (level * 0.12m));
            decimal bidQty = EstimateOrderQuantity(pair, scaleFactor: 0.6m + (level * 0.12m));

            await orderService.PlaceOrderAsync(
                SystemAccounts.MarketMakerAccountId,
                new PlaceOrderRequest(pair.Symbol, OrderSide.Sell.ToString(), OrderType.Limit.ToString(), askPrice, null, askQty, null),
                shouldBroadcast,
                cancellationToken);

            await orderService.PlaceOrderAsync(
                SystemAccounts.MarketMakerAccountId,
                new PlaceOrderRequest(pair.Symbol, OrderSide.Buy.ToString(), OrderType.Limit.ToString(), bidPrice, null, bidQty, null),
                shouldBroadcast,
                cancellationToken);
        }
    }

    private async Task PruneExcessMakerOrdersAsync(
        TradingPair pair,
        OrderBook orderBook,
        OrderCommandService orderService,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> makerOrderIds;
        using (await _orderBookEngine.AcquireSymbolLockAsync(pair.Symbol, cancellationToken))
        {
            makerOrderIds = orderBook.GetOrderIdsByAccount(SystemAccounts.MarketMakerAccountId);
        }

        // 若造市商掛單超過 30 筆，先撤銷較舊的掛單釋放記憶體與鎖定資金
        int excessCount = makerOrderIds.Count - (TargetLevelsPerSide * 2);

        if (excessCount <= 0)
        {
            return;
        }

        int cancelLimit = Math.Min(excessCount + 6, makerOrderIds.Count);

        for (int i = 0; i < cancelLimit; i++)
        {
            try
            {
                await orderService.CancelOrderAsync(
                    SystemAccounts.MarketMakerAccountId,
                    makerOrderIds[i],
                    shouldBroadcast: false,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                // 若剛被使用者撮合完畢則略過即可
                LogPruneOrderSkipped(_logger, makerOrderIds[i], ex);
            }
        }
    }

    private static decimal ComputeTickStep(TradingPair pair, decimal midPrice)
    {
        decimal baseSpread = midPrice * 0.00025m;
        decimal minTick = (decimal)Math.Pow(10, -pair.PricePrecision);

        return Math.Max(minTick, pair.RoundPrice(baseSpread));
    }

    private decimal EstimateOrderQuantity(TradingPair pair, decimal scaleFactor)
    {
        decimal jitter = 0.5m + (decimal)_random.NextDouble() * 1.2m;
        decimal baseQty = pair.Symbol switch
        {
            "BTC_USDT" => 0.08m,
            "ETH_USDT" => 1.2m,
            "SOL_USDT" => 12.0m,
            "BNB_USDT" => 4.5m,
            "DOGE_USDT" => 4_500m,
            _ => 5.0m
        };

        decimal rounded = pair.RoundQuantity(baseQty * scaleFactor * jitter);

        return rounded < pair.MinOrderQuantity ? pair.MinOrderQuantity : rounded;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "造市商行情更新發生暫時性例外，將於下個週期重試")]
    private static partial void LogMarketTickWarning(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "造市商初始盤口深度建置完成")]
    private static partial void LogInitialOrderBooksSeeded(ILogger logger);

    [LoggerMessage(Level = LogLevel.Debug, Message = "造市商撤銷舊掛單 {OrderId} 時該委託單已結束，略過")]
    private static partial void LogPruneOrderSkipped(ILogger logger, Guid orderId, Exception exception);
}
