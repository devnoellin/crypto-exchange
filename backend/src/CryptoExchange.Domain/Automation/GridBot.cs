using CryptoExchange.Domain.Common;

namespace CryptoExchange.Domain.Automation;

/// <summary>
/// 現貨區間量化策略聚合根。
/// 啟動時凍結投入的 USDT，依最新市價穿越價位檔線自動計算低買高賣套利收益，停止時全額解凍本金。
/// </summary>
public sealed class GridBot : AggregateRoot
{
    private const int MinGridCount = 3;
    private const int MaxGridCount = 50;
    private const decimal MinInvestmentUsdt = 100m;

    public Guid AccountId { get; private set; }

    public string Symbol { get; private set; } = string.Empty;

    public decimal LowerPrice { get; private set; }

    public decimal UpperPrice { get; private set; }

    public int GridCount { get; private set; }

    public decimal InvestmentUsdt { get; private set; }

    public GridBotStatus Status { get; private set; }

    public int LastGridIndex { get; private set; }

    public int CompletedArbitrages { get; private set; }

    public decimal RealizedProfitUsdt { get; private set; }

    public long Version { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? StoppedAt { get; private set; }

    public decimal GridStep => (UpperPrice - LowerPrice) / GridCount;

    private GridBot()
    {
    }

    public static GridBot Create(
        Guid accountId,
        string symbol,
        decimal lowerPrice,
        decimal upperPrice,
        int gridCount,
        decimal investmentUsdt,
        decimal currentMarketPrice,
        DateTimeOffset? utcNow = null)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "帳號 ID 不可為空");
        }

        if (lowerPrice <= 0m || upperPrice <= lowerPrice)
        {
            throw new DomainException(ErrorCodes.ValidationError, "策略上限價必須大於下限價");
        }

        if (gridCount < MinGridCount || gridCount > MaxGridCount)
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                $"切分檔位須介於 {MinGridCount} 到 {MaxGridCount} 檔之間");
        }

        if (investmentUsdt < MinInvestmentUsdt)
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                $"最低策略投入金額為 {MinInvestmentUsdt} USDT");
        }

        decimal step = (upperPrice - lowerPrice) / gridCount;
        int initialIndex = ComputeGridIndex(lowerPrice, upperPrice, gridCount, step, currentMarketPrice);

        return new GridBot
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Symbol = symbol.Trim().ToUpperInvariant(),
            LowerPrice = lowerPrice,
            UpperPrice = upperPrice,
            GridCount = gridCount,
            InvestmentUsdt = investmentUsdt,
            Status = GridBotStatus.Running,
            LastGridIndex = initialIndex,
            CompletedArbitrages = 0,
            RealizedProfitUsdt = 0m,
            Version = 1,
            CreatedAt = utcNow ?? DateTimeOffset.UtcNow
        };
    }

    /// <summary>
    /// 依據最新市價檢查是否穿越價位檔線；若向上穿越賣出檔位則回傳本次套利淨利潤（USDT）。
    /// </summary>
    public decimal EvaluatePriceTick(decimal latestPrice)
    {
        if (Status != GridBotStatus.Running)
        {
            return 0m;
        }

        if (latestPrice < LowerPrice || latestPrice > UpperPrice)
        {
            return 0m;
        }

        int currentIndex = ComputeGridIndex(LowerPrice, UpperPrice, GridCount, GridStep, latestPrice);

        if (currentIndex == LastGridIndex)
        {
            return 0m;
        }

        int crossedGrids = Math.Abs(currentIndex - LastGridIndex);
        LastGridIndex = currentIndex;
        Version += 1;

        // 價格上升穿越價位檔線代表完成低買高賣配對套利
        decimal profitRatePerGrid = (GridStep / LowerPrice) * 0.85m;
        decimal allocationPerGrid = InvestmentUsdt / GridCount;
        decimal grossProfit = allocationPerGrid * profitRatePerGrid * crossedGrids;
        decimal netProfit = Math.Round(grossProfit, 4, MidpointRounding.AwayFromZero);

        if (netProfit <= 0m)
        {
            return 0m;
        }

        CompletedArbitrages += crossedGrids;
        RealizedProfitUsdt += netProfit;

        return netProfit;
    }

    public decimal Stop(DateTimeOffset? utcNow = null)
    {
        if (Status != GridBotStatus.Running)
        {
            throw new DomainException(ErrorCodes.ValidationError, "該量化策略已停止");
        }

        Status = GridBotStatus.Stopped;
        StoppedAt = utcNow ?? DateTimeOffset.UtcNow;
        Version += 1;

        return InvestmentUsdt;
    }

    private static int ComputeGridIndex(
        decimal lowerPrice,
        decimal upperPrice,
        int gridCount,
        decimal step,
        decimal price)
    {
        if (price <= lowerPrice)
        {
            return 0;
        }

        if (price >= upperPrice)
        {
            return gridCount;
        }

        return (int)Math.Floor((price - lowerPrice) / step);
    }
}
