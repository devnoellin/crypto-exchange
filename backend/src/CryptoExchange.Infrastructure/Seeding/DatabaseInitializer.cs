using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Accounts;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Orders.Matching;
using CryptoExchange.Domain.Wallets;
using CryptoExchange.Infrastructure.Persistence;

namespace CryptoExchange.Infrastructure.Seeding;

public sealed partial class DatabaseInitializer
{
    private const int InitialKlineCount = 120;
    private const int InitialTradeCount = 25;

    private static readonly IReadOnlyList<(string Symbol, string BaseAsset, string QuoteAsset, decimal Price, int PricePrecision, int QtyPrecision, decimal MinQty)> DefaultPairs =
    [
        ("BTC_USDT", "BTC", "USDT", 96_500.00m, 2, 5, 0.00010m),
        ("ETH_USDT", "ETH", "USDT", 3_420.00m, 2, 4, 0.0010m),
        ("SOL_USDT", "SOL", "USDT", 215.50m, 2, 3, 0.010m),
        ("BNB_USDT", "BNB", "USDT", 685.20m, 2, 3, 0.010m),
        ("DOGE_USDT", "DOGE", "USDT", 0.3850m, 4, 1, 10.0m)
    ];

    private static readonly string[] SupportedAssets = ["USDT", "BTC", "ETH", "SOL", "BNB", "DOGE"];

    private readonly ExchangeDbContext _dbContext;
    private readonly IOrderBookEngine _orderBookEngine;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        ExchangeDbContext dbContext,
        IOrderBookEngine orderBookEngine,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider,
        ILogger<DatabaseInitializer> logger)
    {
        _dbContext = dbContext;
        _orderBookEngine = orderBookEngine;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task InitializeAsync(bool shouldSeedDevAccounts = false, CancellationToken cancellationToken = default)
    {
        // 使用正式 EF Core Migrations 升級資料庫結構，保留既有資料不遺失
        await _dbContext.Database.MigrateAsync(cancellationToken);

        await SeedSystemAccountsAsync(cancellationToken);

        if (shouldSeedDevAccounts)
        {
            await SeedDefaultDevTraderAccountAsync(cancellationToken);
        }

        await SeedTradingPairsAsync(cancellationToken);
        await SeedHistoricalMarketDataAsync(cancellationToken);
        await RestoreOrderBooksAsync(cancellationToken);
    }

    private async Task SeedSystemAccountsAsync(CancellationToken cancellationToken)
    {
        await EnsureSystemAccountWithLiquidityAsync(
            SystemAccounts.MarketMakerAccountId,
            "market-maker@cryptoexchange.internal",
            "System Market Maker",
            cancellationToken);

        await EnsureSystemAccountWithLiquidityAsync(
            SystemAccounts.MarketTakerAccountId,
            "market-taker@cryptoexchange.internal",
            "System Market Taker",
            cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedDefaultDevTraderAccountAsync(CancellationToken cancellationToken)
    {
        const string devTraderEmail = "trader@cryptoexchange.local";
        bool hasExistingDevAccount = await _dbContext.Accounts.AnyAsync(
            account => account.Email == devTraderEmail,
            cancellationToken);

        if (hasExistingDevAccount)
        {
            return;
        }

        string passwordHash = _passwordHasher.HashPassword("Trader1234!");
        UserAccount devTraderAccount = UserAccount.Create(devTraderEmail, passwordHash, "DevTrader");

        await _dbContext.Accounts.AddAsync(devTraderAccount, cancellationToken);

        Dictionary<string, decimal> initialGrants = new()
        {
            ["USDT"] = 100_000m,
            ["BTC"] = 0.5m,
            ["ETH"] = 5m,
            ["SOL"] = 50m,
            ["BNB"] = 20m,
            ["DOGE"] = 10_000m
        };

        foreach (KeyValuePair<string, decimal> grant in initialGrants)
        {
            WalletBalance wallet = WalletBalance.Create(devTraderAccount.Id, grant.Key, grant.Value);

            await _dbContext.WalletBalances.AddAsync(wallet, cancellationToken);
            await _dbContext.WalletLedgers.AddAsync(
                WalletLedger.Record(
                    devTraderAccount.Id,
                    grant.Key,
                    WalletTransactionType.InitialGrant,
                    grant.Value,
                    wallet.Available,
                    wallet.Locked,
                    "INITIAL_DEV_ACCOUNT"),
                cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        LogDevTraderAccountSeeded(_logger, devTraderEmail);
    }

    private async Task EnsureSystemAccountWithLiquidityAsync(
        Guid accountId,
        string email,
        string nickname,
        CancellationToken cancellationToken)
    {
        bool hasExistingSystemAccount = await _dbContext.Accounts.AnyAsync(account => account.Id == accountId, cancellationToken);

        if (!hasExistingSystemAccount)
        {
            UserAccount systemAccount = UserAccount.CreateSystemAccount(accountId, email, nickname);

            await _dbContext.Accounts.AddAsync(systemAccount, cancellationToken);
        }

        foreach (string asset in SupportedAssets)
        {
            bool hasWallet = await _dbContext.WalletBalances.AnyAsync(
                wallet => wallet.AccountId == accountId && wallet.Asset == asset,
                cancellationToken);

            if (!hasWallet)
            {
                decimal reserve = asset == "USDT" ? 500_000_000m : 500_000m;

                await _dbContext.WalletBalances.AddAsync(
                    WalletBalance.Create(accountId, asset, reserve),
                    cancellationToken);
            }
        }
    }

    private async Task SeedTradingPairsAsync(CancellationToken cancellationToken)
    {
        foreach ((string Symbol, string BaseAsset, string QuoteAsset, decimal Price, int PricePrecision, int QtyPrecision, decimal MinQty) pairDef in DefaultPairs)
        {
            bool hasExistingPair = await _dbContext.TradingPairs.AnyAsync(
                pair => pair.Symbol == pairDef.Symbol,
                cancellationToken);

            if (!hasExistingPair)
            {
                TradingPair pair = TradingPair.Create(
                    pairDef.Symbol,
                    pairDef.BaseAsset,
                    pairDef.QuoteAsset,
                    pairDef.Price,
                    pairDef.PricePrecision,
                    pairDef.QtyPrecision,
                    pairDef.MinQty);

                await _dbContext.TradingPairs.AddAsync(pair, cancellationToken);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedHistoricalMarketDataAsync(CancellationToken cancellationToken)
    {
        bool hasKlines = await _dbContext.Klines.AnyAsync(cancellationToken);

        if (hasKlines)
        {
            return;
        }

        LogSeedingHistoricalMarketData(_logger);

        Random random = new(20261214);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        List<TradingPair> pairs = await _dbContext.TradingPairs.AsNoTracking().ToListAsync(cancellationToken);
        List<Kline> seededKlines = [];
        List<Trade> seededTrades = [];

        foreach (TradingPair pair in pairs)
        {
            AppendSeededKlinesForPair(pair, now, random, seededKlines);
            AppendSeededTradesForPair(pair, now, random, seededTrades);
        }

        await _dbContext.Klines.AddRangeAsync(seededKlines, cancellationToken);
        await _dbContext.Trades.AddRangeAsync(seededTrades, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void AppendSeededKlinesForPair(
        TradingPair pair,
        DateTimeOffset now,
        Random random,
        List<Kline> seededKlines)
    {
        foreach (string interval in Kline.SupportedIntervals)
        {
            long intervalSeconds = Kline.GetIntervalSeconds(interval);
            long latestBucket = Kline.GetBucketOpenTimeUnix(now, interval);
            decimal runningPrice = pair.InitialPrice * (0.975m + (decimal)random.NextDouble() * 0.04m);

            for (int i = InitialKlineCount - 1; i >= 0; i--)
            {
                long openTime = latestBucket - (i * intervalSeconds);
                decimal open = pair.RoundPrice(runningPrice);
                // 讓最後一根收在接近基準價，畫面自然銜接即時行情
                decimal driftToAnchor = (pair.InitialPrice - open) * 0.04m;
                decimal volatility = open * (decimal)((random.NextDouble() - 0.5) * 0.008);
                decimal close = pair.RoundPrice(Math.Max(pair.InitialPrice * 0.5m, open + driftToAnchor + volatility));
                decimal wickSpread = open * (decimal)(0.001 + random.NextDouble() * 0.004);
                decimal high = pair.RoundPrice(Math.Max(open, close) + wickSpread);
                decimal low = pair.RoundPrice(Math.Max(pair.InitialPrice * 0.4m, Math.Min(open, close) - wickSpread));
                decimal baseVolume = EstimateTypicalVolume(pair.Symbol, random) * (intervalSeconds / 60m);

                seededKlines.Add(Kline.Create(
                    pair.Symbol,
                    interval,
                    openTime,
                    open,
                    high,
                    low,
                    close,
                    pair.RoundQuantity(baseVolume)));

                runningPrice = close;
            }
        }
    }

    private static void AppendSeededTradesForPair(
        TradingPair pair,
        DateTimeOffset now,
        Random random,
        List<Trade> seededTrades)
    {
        // 補近期成交紀錄供 24h Ticker 與最新成交列表使用
        decimal tradePrice = pair.InitialPrice * 0.992m;

        for (int t = InitialTradeCount; t >= 1; t--)
        {
            decimal delta = tradePrice * (decimal)((random.NextDouble() - 0.48) * 0.0025);

            tradePrice = pair.RoundPrice(tradePrice + delta);

            decimal qty = pair.RoundQuantity(EstimateTypicalVolume(pair.Symbol, random) * 0.15m);

            if (qty < pair.MinOrderQuantity)
            {
                qty = pair.MinOrderQuantity;
            }

            OrderSide side = random.Next(2) == 0 ? OrderSide.Buy : OrderSide.Sell;

            seededTrades.Add(Trade.Create(
                pair.Symbol,
                Guid.NewGuid(),
                Guid.NewGuid(),
                SystemAccounts.MarketMakerAccountId,
                SystemAccounts.MarketTakerAccountId,
                tradePrice,
                qty,
                side,
                buyerFee: 0m,
                sellerFee: 0m,
                feeRate: Trade.DefaultFeeRate,
                executedAt: now.AddMinutes(-t * 2)));
        }
    }

    private async Task RestoreOrderBooksAsync(CancellationToken cancellationToken)
    {
        List<TradingPair> pairs = await _dbContext.TradingPairs.AsNoTracking().ToListAsync(cancellationToken);

        foreach (TradingPair pair in pairs)
        {
            Trade? latestTrade = await _dbContext.Trades
                .AsNoTracking()
                .Where(trade => trade.Symbol == pair.Symbol)
                .OrderByDescending(trade => trade.ExecutedAt)
                .FirstOrDefaultAsync(cancellationToken);
            decimal startingPrice = latestTrade?.Price ?? pair.InitialPrice;

            _orderBookEngine.GetOrCreateOrderBook(pair.Symbol, startingPrice);
        }

        List<Order> activeOrders = await _dbContext.Orders
            .AsNoTracking()
            .Where(order => order.Status == OrderStatus.Open || order.Status == OrderStatus.PartiallyFilled)
            .OrderBy(order => order.CreatedAt)
            .ToListAsync(cancellationToken);

        foreach (Order openOrder in activeOrders)
        {
            if (_orderBookEngine.TryGetOrderBook(openOrder.Symbol, out OrderBook? orderBook) && orderBook is not null)
            {
                orderBook.RestoreOpenOrder(openOrder);
            }
        }

        LogOrderBooksRestored(_logger, pairs.Count, activeOrders.Count);
    }

    private static decimal EstimateTypicalVolume(string symbol, Random random)
    {
        decimal factor = 0.4m + (decimal)random.NextDouble() * 1.6m;

        return symbol switch
        {
            "BTC_USDT" => 0.35m * factor,
            "ETH_USDT" => 4.2m * factor,
            "SOL_USDT" => 35m * factor,
            "BNB_USDT" => 14m * factor,
            "DOGE_USDT" => 18_000m * factor,
            _ => 10m * factor
        };
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "已建立本地開發預設交易帳號：{Email}")]
    private static partial void LogDevTraderAccountSeeded(ILogger logger, string email);

    [LoggerMessage(Level = LogLevel.Information, Message = "初始化 5 組交易對歷史 K 線與成交種子資料...")]
    private static partial void LogSeedingHistoricalMarketData(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "已載入 {PairCount} 組交易對與 {OrderCount} 筆有效委託至記憶體盤口")]
    private static partial void LogOrderBooksRestored(ILogger logger, int pairCount, int orderCount);
}
