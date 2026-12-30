namespace CryptoExchange.Domain.Orders;

public sealed class Trade
{
    public const decimal DefaultFeeRate = 0.001m;

    public Guid Id { get; private set; }

    public string Symbol { get; private set; } = string.Empty;

    public Guid BuyOrderId { get; private set; }

    public Guid SellOrderId { get; private set; }

    public Guid BuyerAccountId { get; private set; }

    public Guid SellerAccountId { get; private set; }

    public decimal Price { get; private set; }

    public decimal Quantity { get; private set; }

    /// <summary>
    /// 買方手續費（以 BaseAsset 計收，例：買入 BTC 扣除 0.1% BTC）。
    /// </summary>
    public decimal BuyerFee { get; private set; }

    /// <summary>
    /// 賣方手續費（以 QuoteAsset 計收，例：賣出 BTC 取得 USDT 扣除 0.1% USDT）。
    /// </summary>
    public decimal SellerFee { get; private set; }

    public decimal FeeRate { get; private set; }

    public OrderSide TakerSide { get; private set; }

    public DateTimeOffset ExecutedAt { get; private set; }

    private Trade()
    {
    }

    public static Trade Create(
        string symbol,
        Guid buyOrderId,
        Guid sellOrderId,
        Guid buyerAccountId,
        Guid sellerAccountId,
        decimal price,
        decimal quantity,
        OrderSide takerSide,
        decimal buyerFee = 0m,
        decimal sellerFee = 0m,
        decimal feeRate = DefaultFeeRate,
        DateTimeOffset? executedAt = null)
    {
        return new Trade
        {
            Id = Guid.NewGuid(),
            Symbol = symbol.ToUpperInvariant(),
            BuyOrderId = buyOrderId,
            SellOrderId = sellOrderId,
            BuyerAccountId = buyerAccountId,
            SellerAccountId = sellerAccountId,
            Price = price,
            Quantity = quantity,
            BuyerFee = buyerFee,
            SellerFee = sellerFee,
            FeeRate = feeRate,
            TakerSide = takerSide,
            ExecutedAt = executedAt ?? DateTimeOffset.UtcNow
        };
    }
}
