using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Application.Features.Orders;

/// <summary>
/// 下單請求參數解析、價格精度驗證與資金凍結輔助工具，從 OrderCommandService 抽離以保持命令服務精簡。
/// </summary>
internal static class OrderRequestValidator
{
    public static decimal ValidateLimitPrice(OrderType type, TradingPair pair, decimal? rawPrice)
    {
        if (type is not (OrderType.Limit or OrderType.StopLimit))
        {
            return 0m;
        }

        if (!rawPrice.HasValue || rawPrice.Value <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "限價或止盈止損單必須填寫大於 0 的委託價格");
        }

        return pair.RoundPrice(rawPrice.Value);
    }

    public static decimal? ValidateStopPrice(OrderType type, TradingPair pair, decimal? rawStopPrice)
    {
        if (type != OrderType.StopLimit)
        {
            return null;
        }

        if (!rawStopPrice.HasValue || rawStopPrice.Value <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "止盈止損單必須填寫大於 0 的觸發價");
        }

        return pair.RoundPrice(rawStopPrice.Value);
    }

    public static OrderSide ParseOrderSide(string rawSide)
    {
        if (Enum.TryParse<OrderSide>(rawSide, ignoreCase: true, out OrderSide side))
        {
            return side;
        }

        throw new DomainException(ErrorCodes.ValidationError, $"無效的買賣方向：{rawSide}");
    }

    public static OrderType ParseOrderType(string rawType)
    {
        if (Enum.TryParse<OrderType>(rawType, ignoreCase: true, out OrderType type))
        {
            return type;
        }

        throw new DomainException(ErrorCodes.ValidationError, $"無效的委託類型：{rawType}");
    }

    public static Order CreateIncomingOrder(
        Guid accountId,
        string symbol,
        OrderSide side,
        OrderType type,
        decimal limitPrice,
        decimal quantity,
        decimal takerInitialLock,
        string? clientOrderId)
    {
        return type == OrderType.Limit
            ? Order.CreateLimit(accountId, symbol, side, limitPrice, quantity, clientOrderId)
            : Order.CreateMarket(accountId, symbol, side, quantity, takerInitialLock, clientOrderId);
    }

    public static void FreezeTakerFunds(
        Guid accountId,
        string takerLockAsset,
        decimal takerInitialLock,
        Guid orderId,
        WalletBalance takerLockWallet,
        List<WalletLedger> ledgers)
    {
        takerLockWallet.Freeze(takerInitialLock);
        ledgers.Add(WalletLedger.Record(
            accountId,
            takerLockAsset,
            WalletTransactionType.OrderFreeze,
            takerInitialLock,
            takerLockWallet.Available,
            takerLockWallet.Locked,
            orderId.ToString()));
    }

    public static void RefundUnfilledMarketOrderIfNeeded(
        Guid accountId,
        OrderType type,
        string takerLockAsset,
        Order incomingOrder,
        WalletBalance takerLockWallet,
        List<WalletLedger> ledgers)
    {
        if (type != OrderType.Market || !incomingOrder.IsActive)
        {
            return;
        }

        decimal refundAmount = incomingOrder.Cancel();

        if (refundAmount <= 0m)
        {
            return;
        }

        takerLockWallet.Unfreeze(refundAmount);
        ledgers.Add(WalletLedger.Record(
            accountId,
            takerLockAsset,
            WalletTransactionType.OrderUnfreeze,
            refundAmount,
            takerLockWallet.Available,
            takerLockWallet.Locked,
            incomingOrder.Id.ToString()));
    }
}
