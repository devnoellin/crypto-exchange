using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Orders.Matching;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Application.Features.Orders;

/// <summary>
/// 撮合結算與盤後即時廣播協調器：
/// 統一處理買賣雙方凍結資金扣款、價格改善退款、0.1% 手續費計算、資金帳本寫入與 Commit 後 SignalR 廣播。
/// </summary>
public sealed class OrderSettlementCoordinator
{
    private const int DefaultOrderBookBroadcastDepth = 26;

    private readonly IMarketBroadcaster _marketBroadcaster;
    private readonly MarketQueryService _marketQueryService;
    private readonly WalletService _walletService;

    public OrderSettlementCoordinator(
        IMarketBroadcaster marketBroadcaster,
        MarketQueryService marketQueryService,
        WalletService walletService)
    {
        _marketBroadcaster = marketBroadcaster;
        _marketQueryService = marketQueryService;
        _walletService = walletService;
    }

    public static decimal ComputeTakerInitialLock(
        OrderSide side,
        OrderType type,
        decimal limitPrice,
        decimal quantity,
        MatchPlan matchPlan)
    {
        if (side == OrderSide.Sell)
        {
            return quantity;
        }

        if (type == OrderType.Limit)
        {
            return limitPrice * quantity;
        }

        return matchPlan.Executions.Sum(execution => execution.ExecutionPrice * execution.Quantity);
    }

    public static HashSet<WalletLockKey> CollectWalletLockKeys(
        Guid takerAccountId,
        TradingPair pair,
        IReadOnlyList<MatchExecution> executions)
    {
        HashSet<WalletLockKey> keys =
        [
            new WalletLockKey(takerAccountId, pair.BaseAsset),
            new WalletLockKey(takerAccountId, pair.QuoteAsset)
        ];

        foreach (MatchExecution execution in executions)
        {
            keys.Add(new WalletLockKey(execution.MakerAccountId, pair.BaseAsset));
            keys.Add(new WalletLockKey(execution.MakerAccountId, pair.QuoteAsset));
        }

        return keys;
    }

    public static SettlementBatchResult SettleExecutions(
        TradingPair pair,
        Order takerOrder,
        IReadOnlyList<MatchExecution> executions,
        IReadOnlyDictionary<Guid, Order> lockedMakerOrders,
        IReadOnlyDictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets,
        List<WalletLedger> ledgers)
    {
        List<Trade> executedTrades = [];
        List<Order> updatedMakerOrders = [];

        foreach (MatchExecution execution in executions)
        {
            if (!lockedMakerOrders.TryGetValue(execution.MakerOrderId, out Order? makerOrder) || !makerOrder.IsActive)
            {
                throw new ConcurrencyConflictException("對手方掛單狀態已變更，觸發撮合安全重試");
            }

            decimal quoteAmount = execution.ExecutionPrice * execution.Quantity;
            (decimal buyerFee, decimal sellerFee) = SettleSingleExecution(
                pair,
                takerOrder,
                makerOrder,
                execution,
                quoteAmount,
                lockedWallets,
                ledgers);

            Guid buyOrderId = takerOrder.Side == OrderSide.Buy ? takerOrder.Id : makerOrder.Id;
            Guid sellOrderId = takerOrder.Side == OrderSide.Sell ? takerOrder.Id : makerOrder.Id;
            Guid buyerId = takerOrder.Side == OrderSide.Buy ? takerOrder.AccountId : makerOrder.AccountId;
            Guid sellerId = takerOrder.Side == OrderSide.Sell ? takerOrder.AccountId : makerOrder.AccountId;

            executedTrades.Add(Trade.Create(
                pair.Symbol,
                buyOrderId,
                sellOrderId,
                buyerId,
                sellerId,
                execution.ExecutionPrice,
                execution.Quantity,
                takerOrder.Side,
                buyerFee,
                sellerFee,
                Trade.DefaultFeeRate));

            if (!updatedMakerOrders.Contains(makerOrder))
            {
                updatedMakerOrders.Add(makerOrder);
            }
        }

        return new SettlementBatchResult(executedTrades, updatedMakerOrders);
    }

    public async Task BroadcastPostTradeUpdatesAsync(
        TradingPair pair,
        OrderBook orderBook,
        Order incomingOrder,
        IReadOnlyList<Order> updatedMakerOrders,
        IReadOnlyList<Trade> executedTrades,
        IReadOnlyList<Kline> updatedKlines,
        IReadOnlyDictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets,
        CancellationToken cancellationToken)
    {
        OrderBookDto bookDto = MarketQueryService.MapOrderBookDto(
            orderBook.GetSnapshot(DefaultOrderBookBroadcastDepth));

        await _marketBroadcaster.BroadcastOrderBookAsync(bookDto, cancellationToken);
        await BroadcastMarketEventsAsync(pair, executedTrades, updatedKlines, cancellationToken);
        await NotifyOrderUpdatesAsync(incomingOrder, updatedMakerOrders, cancellationToken);
        await NotifyAffectedWalletBalancesAsync(lockedWallets, cancellationToken);
    }

    public async Task BroadcastCancellationUpdatesAsync(
        OrderBook orderBook,
        Guid accountId,
        OrderDto cancelledDto,
        WalletBalance refundWallet,
        CancellationToken cancellationToken)
    {
        OrderBookDto bookDto = MarketQueryService.MapOrderBookDto(
            orderBook.GetSnapshot(DefaultOrderBookBroadcastDepth));
        Dictionary<string, decimal> priceMap = await _walletService.BuildUsdtPriceMapAsync(cancellationToken);
        WalletBalanceDto balanceDto = WalletService.MapBalanceDto(refundWallet, priceMap);

        await _marketBroadcaster.BroadcastOrderBookAsync(bookDto, cancellationToken);
        await _marketBroadcaster.NotifyUserOrderAsync(accountId, cancelledDto, cancellationToken);
        await _marketBroadcaster.NotifyUserBalancesAsync(accountId, [balanceDto], cancellationToken);
    }

    public async Task BroadcastStopOrderCreatedAsync(
        Guid accountId,
        OrderDto stopOrderDto,
        WalletBalance frozenWallet,
        CancellationToken cancellationToken)
    {
        Dictionary<string, decimal> priceMap = await _walletService.BuildUsdtPriceMapAsync(cancellationToken);

        await _marketBroadcaster.NotifyUserOrderAsync(accountId, stopOrderDto, cancellationToken);
        await _marketBroadcaster.NotifyUserBalancesAsync(
            accountId,
            [WalletService.MapBalanceDto(frozenWallet, priceMap)],
            cancellationToken);
    }

    private async Task BroadcastMarketEventsAsync(
        TradingPair pair,
        IReadOnlyList<Trade> executedTrades,
        IReadOnlyList<Kline> updatedKlines,
        CancellationToken cancellationToken)
    {
        foreach (Trade trade in executedTrades)
        {
            await _marketBroadcaster.BroadcastTradeAsync(
                MarketQueryService.MapMarketTradeDto(trade),
                cancellationToken);
        }

        foreach (Kline kline in updatedKlines)
        {
            KlineDto klineDto = new(kline.OpenTimeUnix, kline.Open, kline.High, kline.Low, kline.Close, kline.Volume);

            await _marketBroadcaster.BroadcastKlineAsync(
                new KlineUpdateDto(kline.Symbol, kline.Interval, klineDto),
                cancellationToken);
        }

        if (executedTrades.Count > 0)
        {
            TickerDto ticker = await _marketQueryService.GetTickerAsync(pair.Symbol, cancellationToken);

            await _marketBroadcaster.BroadcastTickerAsync(ticker, cancellationToken);
        }
    }

    private async Task NotifyOrderUpdatesAsync(
        Order incomingOrder,
        IReadOnlyList<Order> updatedMakerOrders,
        CancellationToken cancellationToken)
    {
        await _marketBroadcaster.NotifyUserOrderAsync(
            incomingOrder.AccountId,
            OrderQueryService.MapOrderDto(incomingOrder),
            cancellationToken);

        foreach (Order makerOrder in updatedMakerOrders)
        {
            await _marketBroadcaster.NotifyUserOrderAsync(
                makerOrder.AccountId,
                OrderQueryService.MapOrderDto(makerOrder),
                cancellationToken);
        }
    }

    private async Task NotifyAffectedWalletBalancesAsync(
        IReadOnlyDictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets,
        CancellationToken cancellationToken)
    {
        Dictionary<string, decimal> priceMap = await _walletService.BuildUsdtPriceMapAsync(cancellationToken);
        IEnumerable<IGrouping<Guid, WalletBalance>> balancesByAccount = lockedWallets.Values
            .GroupBy(wallet => wallet.AccountId);

        foreach (IGrouping<Guid, WalletBalance> group in balancesByAccount)
        {
            List<WalletBalanceDto> dtos = group
                .Select(wallet => WalletService.MapBalanceDto(wallet, priceMap))
                .ToList();

            await _marketBroadcaster.NotifyUserBalancesAsync(group.Key, dtos, cancellationToken);
        }
    }

    private static (decimal BuyerFee, decimal SellerFee) SettleSingleExecution(
        TradingPair pair,
        Order incomingOrder,
        Order makerOrder,
        MatchExecution execution,
        decimal quoteAmount,
        IReadOnlyDictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets,
        List<WalletLedger> ledgers)
    {
        Order buyOrder = incomingOrder.Side == OrderSide.Buy ? incomingOrder : makerOrder;
        Order sellOrder = incomingOrder.Side == OrderSide.Sell ? incomingOrder : makerOrder;
        decimal buyerReservedForFill = buyOrder.Type is OrderType.Limit or OrderType.StopLimit
            ? buyOrder.Price * execution.Quantity
            : quoteAmount;
        decimal buyerFee = Math.Round(execution.Quantity * Trade.DefaultFeeRate, 8, MidpointRounding.AwayFromZero);
        decimal sellerFee = Math.Round(quoteAmount * Trade.DefaultFeeRate, 8, MidpointRounding.AwayFromZero);
        decimal buyerNetBase = Math.Max(0m, execution.Quantity - buyerFee);
        decimal sellerNetQuote = Math.Max(0m, quoteAmount - sellerFee);

        WalletBalance buyerQuoteWallet = lockedWallets[(buyOrder.AccountId, pair.QuoteAsset)];
        WalletBalance buyerBaseWallet = lockedWallets[(buyOrder.AccountId, pair.BaseAsset)];
        WalletBalance sellerBaseWallet = lockedWallets[(sellOrder.AccountId, pair.BaseAsset)];
        WalletBalance sellerQuoteWallet = lockedWallets[(sellOrder.AccountId, pair.QuoteAsset)];

        ApplyWalletSettlement(
            buyerQuoteWallet,
            buyerBaseWallet,
            sellerBaseWallet,
            sellerQuoteWallet,
            quoteAmount,
            execution.Quantity,
            buyerReservedForFill - quoteAmount,
            buyerNetBase,
            sellerNetQuote);

        buyOrder.ApplyFill(execution.Quantity, execution.ExecutionPrice, buyerReservedForFill);
        sellOrder.ApplyFill(execution.Quantity, execution.ExecutionPrice, execution.Quantity);

        string referenceId = $"{buyOrder.Id:N}:{sellOrder.Id:N}";

        AppendTradeLedgers(
            pair, buyOrder.AccountId, sellOrder.AccountId, quoteAmount, execution.Quantity,
            buyerNetBase, sellerNetQuote, buyerFee, sellerFee,
            buyerQuoteWallet, buyerBaseWallet, sellerBaseWallet, sellerQuoteWallet,
            referenceId, ledgers);

        return (buyerFee, sellerFee);
    }

    private static void ApplyWalletSettlement(
        WalletBalance buyerQuoteWallet,
        WalletBalance buyerBaseWallet,
        WalletBalance sellerBaseWallet,
        WalletBalance sellerQuoteWallet,
        decimal quoteAmount,
        decimal baseQuantity,
        decimal buyerPriceImprovementRefund,
        decimal buyerNetBase,
        decimal sellerNetQuote)
    {
        buyerQuoteWallet.DebitLocked(quoteAmount);

        if (buyerPriceImprovementRefund > 0m)
        {
            buyerQuoteWallet.Unfreeze(buyerPriceImprovementRefund);
        }

        if (buyerNetBase > 0m)
        {
            buyerBaseWallet.Credit(buyerNetBase);
        }

        sellerBaseWallet.DebitLocked(baseQuantity);

        if (sellerNetQuote > 0m)
        {
            sellerQuoteWallet.Credit(sellerNetQuote);
        }
    }

    private static void AppendTradeLedgers(
        TradingPair pair,
        Guid buyerAccountId,
        Guid sellerAccountId,
        decimal quoteAmount,
        decimal baseQuantity,
        decimal buyerNetBase,
        decimal sellerNetQuote,
        decimal buyerFee,
        decimal sellerFee,
        WalletBalance buyerQuoteWallet,
        WalletBalance buyerBaseWallet,
        WalletBalance sellerBaseWallet,
        WalletBalance sellerQuoteWallet,
        string referenceId,
        List<WalletLedger> ledgers)
    {
        ledgers.Add(WalletLedger.Record(
            buyerAccountId, pair.QuoteAsset, WalletTransactionType.TradeDebit,
            quoteAmount, buyerQuoteWallet.Available, buyerQuoteWallet.Locked, referenceId));
        ledgers.Add(WalletLedger.Record(
            buyerAccountId, pair.BaseAsset, WalletTransactionType.TradeCredit,
            buyerNetBase, buyerBaseWallet.Available, buyerBaseWallet.Locked, referenceId));

        if (buyerFee > 0m)
        {
            ledgers.Add(WalletLedger.Record(
                buyerAccountId, pair.BaseAsset, WalletTransactionType.TradeFee,
                buyerFee, buyerBaseWallet.Available, buyerBaseWallet.Locked, referenceId));
        }

        ledgers.Add(WalletLedger.Record(
            sellerAccountId, pair.BaseAsset, WalletTransactionType.TradeDebit,
            baseQuantity, sellerBaseWallet.Available, sellerBaseWallet.Locked, referenceId));
        ledgers.Add(WalletLedger.Record(
            sellerAccountId, pair.QuoteAsset, WalletTransactionType.TradeCredit,
            sellerNetQuote, sellerQuoteWallet.Available, sellerQuoteWallet.Locked, referenceId));

        if (sellerFee > 0m)
        {
            ledgers.Add(WalletLedger.Record(
                sellerAccountId, pair.QuoteAsset, WalletTransactionType.TradeFee,
                sellerFee, sellerQuoteWallet.Available, sellerQuoteWallet.Locked, referenceId));
        }
    }
}
