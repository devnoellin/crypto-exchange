using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Orders.Matching;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Application.Features.Orders;

/// <summary>
/// 止盈止損條件單（Stop-Limit）建立與市價觸發執行器，從 OrderCommandService 抽離以維持單一職責與行數上限。
/// </summary>
internal sealed class StopLimitOrderExecutor
{
    private const int MaxConcurrencyRetries = 3;

    private readonly IMarketRepository _marketRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IOrderBookEngine _orderBookEngine;
    private readonly IUnitOfWork _unitOfWork;
    private readonly OrderSettlementCoordinator _settlementCoordinator;

    public StopLimitOrderExecutor(
        IMarketRepository marketRepository,
        IOrderRepository orderRepository,
        IWalletRepository walletRepository,
        IOrderBookEngine orderBookEngine,
        IUnitOfWork unitOfWork,
        OrderSettlementCoordinator settlementCoordinator)
    {
        _marketRepository = marketRepository;
        _orderRepository = orderRepository;
        _walletRepository = walletRepository;
        _orderBookEngine = orderBookEngine;
        _unitOfWork = unitOfWork;
        _settlementCoordinator = settlementCoordinator;
    }

    public async Task<OrderDto> PlaceStopLimitOrderAsync(
        Guid accountId,
        TradingPair pair,
        OrderSide side,
        decimal stopPrice,
        decimal limitPrice,
        decimal quantity,
        string? clientOrderId,
        bool shouldBroadcast,
        CancellationToken cancellationToken)
    {
        decimal currentMarketPrice = ResolveCurrentMarketPrice(pair);
        string lockAsset = side == OrderSide.Buy ? pair.QuoteAsset : pair.BaseAsset;
        decimal lockAmount = side == OrderSide.Buy ? limitPrice * quantity : quantity;

        for (int attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            try
            {
                return await ExecutePlaceStopLimitTransactionAsync(
                    accountId, pair, side, stopPrice, limitPrice, quantity,
                    currentMarketPrice, lockAsset, lockAmount, clientOrderId, shouldBroadcast, cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                _unitOfWork.ClearChangeTracker();

                if (attempt >= MaxConcurrencyRetries)
                {
                    break;
                }

                await Task.Delay(attempt * 25, cancellationToken);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        throw new DomainException(ErrorCodes.ConcurrencyConflict, "建立止盈止損單併發衝突，請重試", 409);
    }

    public async Task EvaluatePendingStopOrdersAsync(
        TradingPair pair,
        decimal latestMarketPrice,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Order> pendingOrders = await _orderRepository.GetPendingTriggerOrdersBySymbolAsync(
            pair.Symbol, cancellationToken);
        List<Order> triggeredOrders = pendingOrders
            .Where(order => order.ShouldTrigger(latestMarketPrice))
            .ToList();

        if (triggeredOrders.Count == 0)
        {
            return;
        }

        using IDisposable symbolLock = await _orderBookEngine.AcquireSymbolLockAsync(pair.Symbol, cancellationToken);
        OrderBook orderBook = _orderBookEngine.GetOrCreateOrderBook(pair.Symbol, pair.InitialPrice);

        foreach (Order candidate in triggeredOrders)
        {
            await TryTriggerSingleOrderAsync(pair, orderBook, candidate, latestMarketPrice, cancellationToken);
        }
    }

    private decimal ResolveCurrentMarketPrice(TradingPair pair)
    {
        if (_orderBookEngine.TryGetOrderBook(pair.Symbol, out OrderBook? orderBook) && orderBook is not null)
        {
            return orderBook.LastPrice;
        }

        return pair.InitialPrice;
    }

    private async Task<OrderDto> ExecutePlaceStopLimitTransactionAsync(
        Guid accountId,
        TradingPair pair,
        OrderSide side,
        decimal stopPrice,
        decimal limitPrice,
        decimal quantity,
        decimal currentMarketPrice,
        string lockAsset,
        decimal lockAmount,
        string? clientOrderId,
        bool shouldBroadcast,
        CancellationToken cancellationToken)
    {
        Dictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets =
            await _walletRepository.LockAndGetBalancesAsync([new WalletLockKey(accountId, lockAsset)], cancellationToken);
        WalletBalance wallet = lockedWallets[(accountId, lockAsset)];
        Order stopOrder = Order.CreateStopLimit(
            accountId, pair.Symbol, side, stopPrice, limitPrice, quantity, currentMarketPrice, clientOrderId);

        wallet.Freeze(lockAmount);
        await _orderRepository.AddAsync(stopOrder, cancellationToken);
        await _walletRepository.AddLedgerRangeAsync(
            [WalletLedger.Record(
                accountId, lockAsset, WalletTransactionType.OrderFreeze,
                lockAmount, wallet.Available, wallet.Locked, stopOrder.Id.ToString())],
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _unitOfWork.CommitTransactionAsync(cancellationToken);

        OrderDto dto = OrderQueryService.MapOrderDto(stopOrder);

        if (shouldBroadcast)
        {
            await _settlementCoordinator.BroadcastStopOrderCreatedAsync(
                accountId, dto, wallet, cancellationToken);
        }

        return dto;
    }

    private async Task TryTriggerSingleOrderAsync(
        TradingPair pair,
        OrderBook orderBook,
        Order candidate,
        decimal latestMarketPrice,
        CancellationToken cancellationToken)
    {
        OrderBookMemento memento = orderBook.CreateMemento();

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            await ExecuteTriggerOrderTransactionAsync(pair, orderBook, candidate.Id, latestMarketPrice, cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            orderBook.RestoreMemento(memento);
        }
    }

    private async Task ExecuteTriggerOrderTransactionAsync(
        TradingPair pair,
        OrderBook orderBook,
        Guid candidateOrderId,
        decimal latestMarketPrice,
        CancellationToken cancellationToken)
    {
        _unitOfWork.ClearChangeTracker();

        Order? lockedOrder = await _orderRepository.FindByIdForUpdateAsync(candidateOrderId, cancellationToken);

        if (lockedOrder is null || !lockedOrder.ShouldTrigger(latestMarketPrice))
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);

            return;
        }

        lockedOrder.ActivateTrigger();

        MatchPlan matchPlan = orderBook.SimulateMatch(
            lockedOrder.AccountId, lockedOrder.Side, OrderType.Limit,
            lockedOrder.Price, lockedOrder.RemainingQuantity);
        HashSet<WalletLockKey> lockKeys = OrderSettlementCoordinator.CollectWalletLockKeys(
            lockedOrder.AccountId, pair, matchPlan.Executions);
        Dictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets =
            await _walletRepository.LockAndGetBalancesAsync(lockKeys, cancellationToken);
        List<Guid> makerIds = matchPlan.Executions.Select(e => e.MakerOrderId).Distinct().ToList();
        Dictionary<Guid, Order> lockedMakers = await _orderRepository.LockAndGetByIdsAsync(makerIds, cancellationToken);
        List<WalletLedger> ledgers = [];
        SettlementBatchResult settlement = OrderSettlementCoordinator.SettleExecutions(
            pair, lockedOrder, matchPlan.Executions, lockedMakers, lockedWallets, ledgers);
        List<Kline> updatedKlines = await PersistTradesAndKlinesAsync(
            pair.Symbol, settlement.ExecutedTrades, cancellationToken);

        if (ledgers.Count > 0)
        {
            await _walletRepository.AddLedgerRangeAsync(ledgers, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _unitOfWork.CommitTransactionAsync(cancellationToken);

        orderBook.ApplyMatchResult(lockedOrder, matchPlan);

        await _settlementCoordinator.BroadcastPostTradeUpdatesAsync(
            pair, orderBook, lockedOrder, settlement.UpdatedMakerOrders,
            settlement.ExecutedTrades, updatedKlines, lockedWallets, cancellationToken);
    }

    private async Task<List<Kline>> PersistTradesAndKlinesAsync(
        string symbol,
        IReadOnlyList<Trade> executedTrades,
        CancellationToken cancellationToken)
    {
        if (executedTrades.Count == 0)
        {
            return [];
        }

        await _marketRepository.AddTradesAsync(executedTrades, cancellationToken);

        return await _marketRepository.UpsertKlinesForTradesAsync(symbol, executedTrades, cancellationToken);
    }
}
