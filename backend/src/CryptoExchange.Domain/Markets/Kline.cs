namespace CryptoExchange.Domain.Markets;

public sealed class Kline
{
    public static readonly IReadOnlyList<string> SupportedIntervals = ["1m", "5m", "15m", "1h", "4h", "1d"];

    public Guid Id { get; private set; }

    public string Symbol { get; private set; } = string.Empty;

    public string Interval { get; private set; } = string.Empty;

    /// <summary>
    /// 該根 K 線的起始 Unix 秒數（對齊週期邊界），直接對應 TradingView Lightweight Charts。
    /// </summary>
    public long OpenTimeUnix { get; private set; }

    public decimal Open { get; private set; }

    public decimal High { get; private set; }

    public decimal Low { get; private set; }

    public decimal Close { get; private set; }

    public decimal Volume { get; private set; }

    private Kline()
    {
    }

    public static Kline Create(
        string symbol,
        string interval,
        long openTimeUnix,
        decimal open,
        decimal high,
        decimal low,
        decimal close,
        decimal volume)
    {
        return new Kline
        {
            Id = Guid.NewGuid(),
            Symbol = symbol.ToUpperInvariant(),
            Interval = interval,
            OpenTimeUnix = openTimeUnix,
            Open = open,
            High = high,
            Low = low,
            Close = close,
            Volume = volume
        };
    }

    public void UpdateWithTrade(decimal tradePrice, decimal tradeQuantity)
    {
        if (tradePrice > High)
        {
            High = tradePrice;
        }

        if (tradePrice < Low)
        {
            Low = tradePrice;
        }

        Close = tradePrice;
        Volume += tradeQuantity;
    }

    public static long GetBucketOpenTimeUnix(DateTimeOffset timestamp, string interval)
    {
        long intervalSeconds = GetIntervalSeconds(interval);
        long unixSeconds = timestamp.ToUnixTimeSeconds();

        return unixSeconds - (unixSeconds % intervalSeconds);
    }

    public static long GetIntervalSeconds(string interval)
    {
        return interval switch
        {
            "1m" => 60,
            "5m" => 300,
            "15m" => 900,
            "1h" => 3600,
            "4h" => 14400,
            "1d" => 86400,
            _ => 60
        };
    }
}
