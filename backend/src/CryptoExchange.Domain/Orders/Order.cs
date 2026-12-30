using CryptoExchange.Domain.Common;

namespace CryptoExchange.Domain.Orders;

/// <summary>
/// 委託單聚合根。
/// 透過 Version 欄位實作樂觀鎖，防止「撤單與撮合同時發生」造成重複退款或狀態污染。
/// </summary>
public sealed class Order : AggregateRoot
{
    public Guid AccountId { get; private set; }

    public string? ClientOrderId { get; private set; }

    public string Symbol { get; private set; } = string.Empty;

    public OrderSide Side { get; private set; }

    public OrderType Type { get; private set; }

    public decimal Price { get; private set; }

    /// <summary>
    /// 止盈止損單（Stop-Limit）觸發價，一般限價/市價單為 null。
    /// </summary>
    public decimal? StopPrice { get; private set; }

    public TriggerDirection TriggerDirection { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal FilledQuantity { get; private set; }

    public decimal CumulativeQuoteQuantity { get; private set; }

    /// <summary>
    /// 本筆委託目前仍凍結在錢包中的金額（買單為 QuoteAsset，賣單為 BaseAsset）。
    /// 精準追蹤可確保部分成交與撤單時解凍零誤差。
    /// </summary>
    public decimal RemainingLockedAmount { get; private set; }

    public OrderStatus Status { get; private set; }

    public long Version { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public decimal RemainingQuantity => Quantity - FilledQuantity;

    public decimal AveragePrice =>
        FilledQuantity > 0m
            ? Math.Round(CumulativeQuoteQuantity / FilledQuantity, 8, MidpointRounding.AwayFromZero)
            : 0m;

    public bool IsActive => Status is OrderStatus.Open or OrderStatus.PartiallyFilled or OrderStatus.PendingTrigger;

    public bool IsPendingTrigger => Status == OrderStatus.PendingTrigger;

    private Order()
    {
    }

    public static Order CreateLimit(
        Guid accountId,
        string symbol,
        OrderSide side,
        decimal price,
        decimal quantity,
        string? clientOrderId = null)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "帳號 ID 不可為空");
        }

        if (price <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "限價單價格必須大於 0");
        }

        if (quantity <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "委託數量必須大於 0");
        }

        decimal initialLocked = side == OrderSide.Buy ? price * quantity : quantity;
        DateTimeOffset now = DateTimeOffset.UtcNow;

        return new Order
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            ClientOrderId = NormalizeClientOrderId(clientOrderId),
            Symbol = symbol.Trim().ToUpperInvariant(),
            Side = side,
            Type = OrderType.Limit,
            Price = price,
            StopPrice = null,
            TriggerDirection = TriggerDirection.None,
            Quantity = quantity,
            FilledQuantity = 0m,
            CumulativeQuoteQuantity = 0m,
            RemainingLockedAmount = initialLocked,
            Status = OrderStatus.Open,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public static Order CreateStopLimit(
        Guid accountId,
        string symbol,
        OrderSide side,
        decimal stopPrice,
        decimal limitPrice,
        decimal quantity,
        decimal currentMarketPrice,
        string? clientOrderId = null)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "帳號 ID 不可為空");
        }

        if (stopPrice <= 0m || limitPrice <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "觸發價與委託價必須大於 0");
        }

        if (quantity <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "委託數量必須大於 0");
        }

        TriggerDirection direction = stopPrice >= currentMarketPrice
            ? TriggerDirection.Above
            : TriggerDirection.Below;

        decimal initialLocked = side == OrderSide.Buy ? limitPrice * quantity : quantity;
        DateTimeOffset now = DateTimeOffset.UtcNow;

        return new Order
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            ClientOrderId = NormalizeClientOrderId(clientOrderId),
            Symbol = symbol.Trim().ToUpperInvariant(),
            Side = side,
            Type = OrderType.StopLimit,
            Price = limitPrice,
            StopPrice = stopPrice,
            TriggerDirection = direction,
            Quantity = quantity,
            FilledQuantity = 0m,
            CumulativeQuoteQuantity = 0m,
            RemainingLockedAmount = initialLocked,
            Status = OrderStatus.PendingTrigger,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public bool ShouldTrigger(decimal latestMarketPrice)
    {
        if (Status != OrderStatus.PendingTrigger || !StopPrice.HasValue)
        {
            return false;
        }

        if (TriggerDirection == TriggerDirection.Above)
        {
            return latestMarketPrice >= StopPrice.Value;
        }

        if (TriggerDirection == TriggerDirection.Below)
        {
            return latestMarketPrice <= StopPrice.Value;
        }

        return false;
    }

    public void ActivateTrigger()
    {
        if (Status != OrderStatus.PendingTrigger)
        {
            throw new DomainException(ErrorCodes.ValidationError, "僅待觸發的止盈止損單可啟動");
        }

        Status = OrderStatus.Open;
        TouchVersion();
    }

    public static Order CreateMarket(
        Guid accountId,
        string symbol,
        OrderSide side,
        decimal quantity,
        decimal initialLockedAmount,
        string? clientOrderId = null)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "帳號 ID 不可為空");
        }

        if (quantity <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "委託數量必須大於 0");
        }

        if (initialLockedAmount <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "市價單鎖定資金必須大於 0");
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;

        return new Order
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            ClientOrderId = NormalizeClientOrderId(clientOrderId),
            Symbol = symbol.Trim().ToUpperInvariant(),
            Side = side,
            Type = OrderType.Market,
            Price = 0m,
            Quantity = quantity,
            FilledQuantity = 0m,
            CumulativeQuoteQuantity = 0m,
            RemainingLockedAmount = initialLockedAmount,
            Status = OrderStatus.Open,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void ApplyFill(decimal fillQuantity, decimal executionPrice, decimal consumedLockedAmount)
    {
        if (!IsActive)
        {
            throw new DomainException(ErrorCodes.ValidationError, "非有效委託單不可執行成交");
        }

        if (fillQuantity <= 0m || fillQuantity > RemainingQuantity)
        {
            throw new DomainException(ErrorCodes.ValidationError, "成交數量超出委託剩餘量");
        }

        if (executionPrice <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "成交價格必須大於 0");
        }

        if (consumedLockedAmount < 0m || consumedLockedAmount > RemainingLockedAmount)
        {
            throw new DomainException(ErrorCodes.ValidationError, "扣除的鎖定資金超出本單剩餘凍結量");
        }

        FilledQuantity += fillQuantity;
        CumulativeQuoteQuantity += fillQuantity * executionPrice;
        RemainingLockedAmount -= consumedLockedAmount;

        if (RemainingQuantity == 0m)
        {
            Status = OrderStatus.Filled;
            RemainingLockedAmount = 0m;
        }
        else
        {
            Status = OrderStatus.PartiallyFilled;
        }

        TouchVersion();
    }

    /// <summary>
    /// 取消委託並回傳應解凍退回可用餘額的金額。
    /// </summary>
    public decimal Cancel(DateTimeOffset? utcNow = null)
    {
        if (!IsActive)
        {
            throw new DomainException(ErrorCodes.OrderCannotCancel, "僅限掛單中或部分成交的委託可撤單");
        }

        decimal refundAmount = RemainingLockedAmount;
        RemainingLockedAmount = 0m;
        Status = OrderStatus.Cancelled;
        TouchVersion(utcNow);

        return refundAmount;
    }

    private void TouchVersion(DateTimeOffset? utcNow = null)
    {
        Version += 1;
        UpdatedAt = utcNow ?? DateTimeOffset.UtcNow;
    }

    private static string? NormalizeClientOrderId(string? clientOrderId)
    {
        if (string.IsNullOrWhiteSpace(clientOrderId))
        {
            return null;
        }

        return clientOrderId.Trim();
    }
}
