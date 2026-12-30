using CryptoExchange.Domain.Common;

namespace CryptoExchange.Domain.Markets;

public sealed class TradingPair
{
    public string Symbol { get; private set; } = string.Empty;

    public string BaseAsset { get; private set; } = string.Empty;

    public string QuoteAsset { get; private set; } = string.Empty;

    public decimal InitialPrice { get; private set; }

    public int PricePrecision { get; private set; }

    public int QuantityPrecision { get; private set; }

    public decimal MinOrderQuantity { get; private set; }

    public bool IsActive { get; private set; }

    private TradingPair()
    {
    }

    public static TradingPair Create(
        string symbol,
        string baseAsset,
        string quoteAsset,
        decimal initialPrice,
        int pricePrecision,
        int quantityPrecision,
        decimal minOrderQuantity)
    {
        if (string.IsNullOrWhiteSpace(symbol) || initialPrice <= 0m || minOrderQuantity <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "交易對設定參數無效");
        }

        return new TradingPair
        {
            Symbol = symbol.Trim().ToUpperInvariant(),
            BaseAsset = baseAsset.Trim().ToUpperInvariant(),
            QuoteAsset = quoteAsset.Trim().ToUpperInvariant(),
            InitialPrice = initialPrice,
            PricePrecision = pricePrecision,
            QuantityPrecision = quantityPrecision,
            MinOrderQuantity = minOrderQuantity,
            IsActive = true
        };
    }

    public decimal RoundPrice(decimal rawPrice)
    {
        return Math.Round(rawPrice, PricePrecision, MidpointRounding.AwayFromZero);
    }

    public decimal RoundQuantity(decimal rawQuantity)
    {
        return Math.Round(rawQuantity, QuantityPrecision, MidpointRounding.ToZero);
    }
}
