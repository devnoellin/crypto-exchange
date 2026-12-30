using Microsoft.Extensions.Logging;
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
/// 交易寫入與撤單命令服務（CQRS 命令側）。
/// 併發防污染保障：ClientOrderId 冪等、Symbol 互斥鎖、PostgreSQL 升冪悲觀鎖、樂觀鎖重試與 Commit 後廣播。
/// </summary>
public sealed partial class OrderCommandService
{
    private const int MaxConcurrencyRetries = 3;

    private readonly IMarketRepository _marketRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IOrderBookEngine _orderBookEngine;
    private readonly IUnitOfWork _unitOfWork;
    private readonly OrderSettlementCoordinator _settlementCoordinator;
    private readonly StopLimitOrderExecutor _stopLimitExecutor;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OrderCommandService> _logger;

    public OrderCommandService(
        IMarketRepository marketRepository,
        IOrderRepository orderRepository,
        IWalletRepository walletRepository,
        IOrderBookEngine orderBookEngine,
        IUnitOfWork unitOfWork,
        OrderSettlementCoordinator settlementCoordinator,
        TimeProvider timeProvider,
        ILogger<OrderCommandService> logger)
    {
        _marketRepository = marketRepository;
        _orderRepository = orderRepository;
        _walletRepository = walletRepository;
        _orderBookEngine = orderBookEngine;
        _unitOfWork = unitOfWork;
        _settlementCoordinator = settlementCoordinator;
        _stopLimitExecutor = new StopLimitOrderExecutor(
            marketRepository, orderRepository, walletRepository, orderBookEngine, unitOfWork, settlementCoordinator);
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<OrderDto> PlaceOrderAsync(
        Guid accountId,
        PlaceOrderRequest request,
        bool shouldBroadcast = true,
        CancellationToken cancellationToken = default)
    {
        ValidatedOrderInput validated = await ValidatePlaceOrderRequestAsync(request, cancellationToken);
        OrderDto? idempotentOrder = await TryFindIdempotentOrderAsync(accountId, request.ClientOrderId, cancellationToken);

        if (idempotentOrder is not null)
        {
            return idempotentOrder;
        }

        if (validated.Type == OrderType.StopLimit && validated.StopPrice.HasValue)
        {
            return await _stopLimitExecutor.PlaceStopLimitOrderAsync(
                accountId, validated.Pair, validated.Side, validated.StopPrice.Value,
                validated.LimitPrice, validated.Quantity, request.ClientOrderId, shouldBroadcast, cancellationToken);
        }

        return await ExecuteOrderBookTransactionWithRetryAsync(
            validated.Pair,
            "下單",
            "交易併發衝突，請重新送出下單",
            orderBook => ExecutePlaceOrderTransactionAsync(
                accountId, validated, request.ClientOrderId, orderBook, shouldBroadcast, cancellationToken),
            cancellationToken);
    }

    public async Task<OrderDto> CancelOrderAsync(
        Guid accountId,
        Guid orderId,
        bool shouldBroadcast = true,
        CancellationToken cancellationToken = default)
    {
        Order? preloadedOrder = await _orderRepository.FindByIdForUpdateAsync(orderId, cancellationToken);

        if (preloadedOrder is null || preloadedOrder.AccountId != accountId)
        {
            throw new DomainException(ErrorCodes.OrderNotFound, "找不到該筆委託單", 404);
        }

        TradingPair pair = await ValidateAndLoadPairAsync(preloadedOrder.Symbol, cancellationToken);

        return await ExecuteOrderBookTransactionWithRetryAsync(
            pair,
            "撤單",
            "撤單併發衝突，請重新整理後再試",
            orderBook => ExecuteCancelOrderTransactionAsync(
                accountId, orderId, pair, orderBook, shouldBroadcast, cancellationToken),
            cancellationToken);
    }

    public async Task<IReadOnlyList<OrderDto>> CancelAllOpenOrdersAsync(
        Guid accountId,
        string? symbol,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Order> openOrders = await _orderRepository.GetOpenOrdersAsync(
            accountId, symbol, cancellationToken);
        List<OrderDto> cancelledOrders = [];

        foreach (Order openOrder in openOrders)
        {
            try
            {
                OrderDto cancelled = await CancelOrderAsync(
                    accountId, openOrder.Id, shouldBroadcast: true, cancellationToken);

                cancelledOrders.Add(cancelled);
            }
            catch (DomainException ex) when (ex.Code is ErrorCodes.OrderNotFound or ErrorCodes.OrderCannotCancel)
            {
                // 若迴圈期間已被剛好撮合完成，略過該筆並繼續撤銷其餘有效掛單
                LogCancelAllSkippedEndedOrder(_logger, openOrder.Id, ex);
            }
        }

        return cancelledOrders;
    }

    public async Task EvaluatePendingStopOrdersAsync(
        string symbol,
        decimal latestMarketPrice,
        CancellationToken cancellationToken = default)
    {
        TradingPair pair = await ValidateAndLoadPairAsync(symbol, cancellationToken);

        await _stopLimitExecutor.EvaluatePendingStopOrdersAsync(pair, latestMarketPrice, cancellationToken);
    }

    private async Task<ValidatedOrderInput> ValidatePlaceOrderRequestAsync(
        PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        TradingPair pair = await ValidateAndLoadPairAsync(request.Symbol, cancellationToken);
        OrderSide side = OrderRequestValidator.ParseOrderSide(request.Side);
        OrderType type = OrderRequestValidator.ParseOrderType(request.Type);
        decimal normalizedQuantity = pair.RoundQuantity(request.Quantity);

        if (normalizedQuantity < pair.MinOrderQuantity)
        {
            throw new DomainException(
                ErrorCodes.MinOrderQuantity,
                $"最小下單數量為 {pair.MinOrderQuantity} {pair.BaseAsset}");
        }

        decimal normalizedPrice = OrderRequestValidator.ValidateLimitPrice(type, pair, request.Price);
        decimal? normalizedStopPrice = OrderRequestValidator.ValidateStopPrice(type, pair, request.StopPrice);

        return new ValidatedOrderInput(pair, side, type, normalizedQuantity, normalizedPrice, normalizedStopPrice);
    }

    private async Task<OrderDto?> TryFindIdempotentOrderAsync(
        Guid accountId,
        string? clientOrderId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(clientOrderId))
        {
            return null;
        }

        Order? existingOrder = await _orderRepository.FindByClientOrderIdAsync(
            accountId, clientOrderId.Trim(), cancellationToken);

        return existingOrder is null ? null : OrderQueryService.MapOrderDto(existingOrder);
    }

    private async Task<OrderDto> ExecuteOrderBookTransactionWithRetryAsync(
        TradingPair pair,
        string operationName,
        string conflictMessage,
        Func<OrderBook, Task<OrderDto>> action,
        CancellationToken cancellationToken)
    {
        using IDisposable symbolLock = await _orderBookEngine.AcquireSymbolLockAsync(pair.Symbol, cancellationToken);
        OrderBook orderBook = _orderBookEngine.GetOrCreateOrderBook(pair.Symbol, pair.InitialPrice);

        for (int attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            OrderBookMemento memento = orderBook.CreateMemento();

            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            try
            {
                return await action(orderBook);
            }
            catch (ConcurrencyConflictException ex)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                _unitOfWork.ClearChangeTracker();
                orderBook.RestoreMemento(memento);

                if (attempt >= MaxConcurrencyRetries)
                {
                    break;
                }

                LogConcurrencyConflictRetry(_logger, operationName, attempt, ex);
                await Task.Delay(TimeSpan.FromMilliseconds(attempt * 25), _timeProvider, cancellationToken);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                orderBook.RestoreMemento(memento);
                throw;
            }
        }

        throw new DomainException(ErrorCodes.ConcurrencyConflict, conflictMessage, 409);
    }

    private async Task<OrderDto> ExecutePlaceOrderTransactionAsync(
        Guid accountId,
        ValidatedOrderInput input,
        string? clientOrderId,
        OrderBook orderBook,
        bool shouldBroadcast,
        CancellationToken cancellationToken)
    {
        MatchPlan matchPlan = orderBook.SimulateMatch(
            accountId, input.Side, input.Type, input.LimitPrice, input.Quantity);

        if (input.Type == OrderType.Market && matchPlan.Executions.Count == 0)
        {
            throw new DomainException(ErrorCodes.NoLiquidity, "目前對手盤無足夠流動性可執行市價單");
        }

        decimal takerInitialLock = OrderSettlementCoordinator.ComputeTakerInitialLock(
            input.Side, input.Type, input.LimitPrice, input.Quantity, matchPlan);
        Order incomingOrder = OrderRequestValidator.CreateIncomingOrder(
            accountId, input.Pair.Symbol, input.Side, input.Type, input.LimitPrice, input.Quantity, takerInitialLock, clientOrderId);

        (Dictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets, Dictionary<Guid, Order> lockedMakerOrders) =
            await LockWalletsAndMakersAsync(accountId, input.Pair, matchPlan.Executions, cancellationToken);

        List<WalletLedger> ledgers = [];
        string takerLockAsset = input.Side == OrderSide.Buy ? input.Pair.QuoteAsset : input.Pair.BaseAsset;
        WalletBalance takerLockWallet = lockedWallets[(accountId, takerLockAsset)];

        OrderRequestValidator.FreezeTakerFunds(
            accountId, takerLockAsset, takerInitialLock, incomingOrder.Id, takerLockWallet, ledgers);
        await _orderRepository.AddAsync(incomingOrder, cancellationToken);

        SettlementBatchResult settlement = OrderSettlementCoordinator.SettleExecutions(
            input.Pair, incomingOrder, matchPlan.Executions, lockedMakerOrders, lockedWallets, ledgers);

        OrderRequestValidator.RefundUnfilledMarketOrderIfNeeded(
            accountId, input.Type, takerLockAsset, incomingOrder, takerLockWallet, ledgers);

        List<Kline> updatedKlines = await PersistTradesAndKlinesAsync(
            input.Pair.Symbol, settlement.ExecutedTrades, cancellationToken);

        await _walletRepository.AddLedgerRangeAsync(ledgers, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _unitOfWork.CommitTransactionAsync(cancellationToken);

        orderBook.ApplyMatchResult(incomingOrder, matchPlan);

        if (shouldBroadcast)
        {
            await _settlementCoordinator.BroadcastPostTradeUpdatesAsync(
                input.Pair, orderBook, incomingOrder, settlement.UpdatedMakerOrders,
                settlement.ExecutedTrades, updatedKlines, lockedWallets, cancellationToken);
        }

        return OrderQueryService.MapOrderDto(incomingOrder);
    }

    private async Task<OrderDto> ExecuteCancelOrderTransactionAsync(
        Guid accountId,
        Guid orderId,
        TradingPair pair,
        OrderBook orderBook,
        bool shouldBroadcast,
        CancellationToken cancellationToken)
    {
        _unitOfWork.ClearChangeTracker();

        Order? lockedOrder = await _orderRepository.FindByIdForUpdateAsync(orderId, cancellationToken);

        if (lockedOrder is null || lockedOrder.AccountId != accountId)
        {
            throw new DomainException(ErrorCodes.OrderNotFound, "找不到該筆委託單", 404);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        decimal refundAmount = lockedOrder.Cancel(now);
        string refundAsset = lockedOrder.Side == OrderSide.Buy ? pair.QuoteAsset : pair.BaseAsset;
        Dictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets =
            await _walletRepository.LockAndGetBalancesAsync([new WalletLockKey(accountId, refundAsset)], cancellationToken);
        WalletBalance refundWallet = lockedWallets[(accountId, refundAsset)];

        if (refundAmount > 0m)
        {
            refundWallet.Unfreeze(refundAmount, now);

            WalletLedger ledger = WalletLedger.Record(
                accountId, refundAsset, WalletTransactionType.OrderUnfreeze,
                refundAmount, refundWallet.Available, refundWallet.Locked, lockedOrder.Id.ToString(), now);

            await _walletRepository.AddLedgerRangeAsync([ledger], cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _unitOfWork.CommitTransactionAsync(cancellationToken);

        orderBook.RemoveOrder(lockedOrder.Id);
        OrderDto cancelledDto = OrderQueryService.MapOrderDto(lockedOrder);

        if (shouldBroadcast)
        {
            await _settlementCoordinator.BroadcastCancellationUpdatesAsync(
                orderBook, accountId, cancelledDto, refundWallet, cancellationToken);
        }

        return cancelledDto;
    }

    private async Task<(Dictionary<(Guid AccountId, string Asset), WalletBalance> LockedWallets, Dictionary<Guid, Order> LockedMakerOrders)>
        LockWalletsAndMakersAsync(
            Guid accountId,
            TradingPair pair,
            IReadOnlyList<MatchExecution> executions,
            CancellationToken cancellationToken)
    {
        HashSet<WalletLockKey> lockKeys = OrderSettlementCoordinator.CollectWalletLockKeys(accountId, pair, executions);
        Dictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets =
            await _walletRepository.LockAndGetBalancesAsync(lockKeys, cancellationToken);
        List<Guid> makerOrderIds = executions.Select(execution => execution.MakerOrderId).Distinct().ToList();
        Dictionary<Guid, Order> lockedMakerOrders = await _orderRepository.LockAndGetByIdsAsync(makerOrderIds, cancellationToken);

        return (lockedWallets, lockedMakerOrders);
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

    private async Task<TradingPair> ValidateAndLoadPairAsync(string symbol, CancellationToken cancellationToken)
    {
        string normalizedSymbol = symbol.Trim().ToUpperInvariant();
        TradingPair? pair = await _marketRepository.FindPairAsync(normalizedSymbol, cancellationToken);

        if (pair is null || !pair.IsActive)
        {
            throw new DomainException(ErrorCodes.SymbolNotFound, $"找不到交易對：{normalizedSymbol}", 404);
        }

        return pair;
    }

    private sealed record ValidatedOrderInput(
        TradingPair Pair,
        OrderSide Side,
        OrderType Type,
        decimal Quantity,
        decimal LimitPrice,
        decimal? StopPrice);

    [LoggerMessage(Level = LogLevel.Debug, Message = "批次撤單略過已結束委託單 {OrderId}")]
    private static partial void LogCancelAllSkippedEndedOrder(ILogger logger, Guid orderId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Operation}併發衝突（第 {Attempt} 次），回滾並重試")]
    private static partial void LogConcurrencyConflictRetry(ILogger logger, string operation, int attempt, Exception exception);
}
