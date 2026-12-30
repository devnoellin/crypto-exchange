namespace CryptoExchange.Application.Features.Analytics;

public sealed record AssetPositionPnlDto(
    string Asset,
    decimal HoldingQuantity,
    decimal AverageEntryPrice,
    decimal CurrentPrice,
    decimal MarketValueUsdt,
    decimal UnrealizedPnlUsdt,
    decimal UnrealizedPnlPercent,
    decimal RealizedPnlUsdt,
    decimal AllocationPercent);

public sealed record EquityPointDto(
    string Label,
    decimal EquityUsdt);

public sealed record PortfolioAnalyticsDto(
    decimal TotalEquityUsdt,
    decimal TotalUnrealizedPnlUsdt,
    decimal TotalRealizedPnlUsdt,
    decimal TotalFeesPaidUsdt,
    decimal WinRatePercent,
    int TotalTradesCount,
    IReadOnlyList<AssetPositionPnlDto> Positions,
    IReadOnlyList<EquityPointDto> EquityCurve);
