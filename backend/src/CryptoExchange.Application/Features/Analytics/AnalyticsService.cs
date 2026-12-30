using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Application.Features.Analytics;

public sealed class AnalyticsService
{
    private readonly IWalletRepository _walletRepository;
    private readonly IMarketRepository _marketRepository;
    private readonly WalletService _walletService;
    private readonly TimeProvider _timeProvider;

    public AnalyticsService(
        IWalletRepository walletRepository,
        IMarketRepository marketRepository,
        WalletService walletService,
        TimeProvider timeProvider)
    {
        _walletRepository = walletRepository;
        _marketRepository = marketRepository;
        _walletService = walletService;
        _timeProvider = timeProvider;
    }

    public async Task<PortfolioAnalyticsDto> GetPortfolioAnalyticsAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        DateTimeOffset asOfUtc = _timeProvider.GetUtcNow();
        IReadOnlyList<WalletBalance> balances = await _walletRepository.GetByAccountIdAsync(accountId, cancellationToken);
        IReadOnlyList<Trade> allUserTrades = await _marketRepository.GetUserTradesAsync(accountId, null, 500, cancellationToken);
        List<Trade> userTrades = allUserTrades
            .Where(trade => trade.ExecutedAt <= asOfUtc)
            .ToList();
        Dictionary<string, decimal> priceMap = await _walletService.BuildUsdtPriceMapAsync(cancellationToken);

        TradeCostSummary tradeSummary = AggregateTradeCostBasis(userTrades, accountId);
        decimal totalEquityUsdt = CalculateTotalEquityUsdt(balances, priceMap);
        PositionPnlSummary positionSummary = BuildPositionPnlSummary(
            balances,
            priceMap,
            tradeSummary.CostTracker,
            totalEquityUsdt);

        decimal winRate = tradeSummary.TotalSellCount > 0
            ? Math.Round(
                ((decimal)tradeSummary.ProfitableSellCount / tradeSummary.TotalSellCount) * 100m,
                1,
                MidpointRounding.AwayFromZero)
            : 100m;

        List<EquityPointDto> equityCurve = BuildEquityCurve(
            totalEquityUsdt,
            positionSummary.TotalUnrealizedPnl + positionSummary.TotalRealizedPnl);

        return new PortfolioAnalyticsDto(
            Math.Round(totalEquityUsdt, 2, MidpointRounding.AwayFromZero),
            Math.Round(positionSummary.TotalUnrealizedPnl, 2, MidpointRounding.AwayFromZero),
            Math.Round(positionSummary.TotalRealizedPnl, 2, MidpointRounding.AwayFromZero),
            Math.Round(tradeSummary.TotalFeesUsdt, 2, MidpointRounding.AwayFromZero),
            winRate,
            userTrades.Count,
            positionSummary.Positions,
            equityCurve);
    }

    private static TradeCostSummary AggregateTradeCostBasis(
        IReadOnlyList<Trade> userTrades,
        Guid accountId)
    {
        Dictionary<string, (decimal Qty, decimal CostUsdt, decimal RealizedPnl)> costTracker =
            new(StringComparer.OrdinalIgnoreCase);

        decimal totalFeesUsdt = 0m;
        int profitableSellCount = 0;
        int totalSellCount = 0;

        foreach (Trade trade in userTrades.OrderBy(item => item.ExecutedAt))
        {
            string baseAsset = trade.Symbol.Split('_')[0];
            bool isBuyer = trade.BuyerAccountId == accountId;
            decimal unitPrice = trade.Price;

            if (!costTracker.TryGetValue(baseAsset, out (decimal Qty, decimal CostUsdt, decimal RealizedPnl) state))
            {
                state = (0m, 0m, 0m);
            }

            if (isBuyer)
            {
                decimal netQty = Math.Max(0m, trade.Quantity - trade.BuyerFee);

                state.Qty += netQty;
                state.CostUsdt += trade.Quantity * unitPrice;
                totalFeesUsdt += trade.BuyerFee * unitPrice;
            }
            else
            {
                totalSellCount += 1;
                decimal avgCost = state.Qty > 0m ? state.CostUsdt / state.Qty : unitPrice;
                decimal proceeds = (trade.Quantity * unitPrice) - trade.SellerFee;
                decimal realizedDelta = proceeds - (trade.Quantity * avgCost);

                state.RealizedPnl += realizedDelta;
                if (realizedDelta >= 0m)
                {
                    profitableSellCount += 1;
                }

                decimal soldQty = Math.Min(state.Qty, trade.Quantity);

                state.Qty -= soldQty;
                state.CostUsdt = Math.Max(0m, state.CostUsdt - (soldQty * avgCost));
                totalFeesUsdt += trade.SellerFee;
            }

            costTracker[baseAsset] = state;
        }

        return new TradeCostSummary(costTracker, totalFeesUsdt, profitableSellCount, totalSellCount);
    }

    private static decimal CalculateTotalEquityUsdt(
        IReadOnlyList<WalletBalance> balances,
        Dictionary<string, decimal> priceMap)
    {
        decimal totalEquityUsdt = 0m;

        foreach (WalletBalance balance in balances)
        {
            decimal currentPrice = priceMap.TryGetValue(balance.Asset, out decimal price) ? price : 0m;
            totalEquityUsdt += balance.Total * currentPrice;
        }

        return totalEquityUsdt;
    }

    private static PositionPnlSummary BuildPositionPnlSummary(
        IReadOnlyList<WalletBalance> balances,
        Dictionary<string, decimal> priceMap,
        Dictionary<string, (decimal Qty, decimal CostUsdt, decimal RealizedPnl)> costTracker,
        decimal totalEquityUsdt)
    {
        List<AssetPositionPnlDto> positions = [];
        decimal totalUnrealizedPnl = 0m;
        decimal totalRealizedPnl = 0m;

        foreach (WalletBalance balance in balances)
        {
            (AssetPositionPnlDto position, decimal unrealizedPnl, decimal realizedPnl) =
                BuildAssetPosition(balance, priceMap, costTracker, totalEquityUsdt);

            totalUnrealizedPnl += unrealizedPnl;
            totalRealizedPnl += realizedPnl;
            positions.Add(position);
        }

        List<AssetPositionPnlDto> sortedPositions = positions
            .OrderByDescending(position => position.MarketValueUsdt)
            .ToList();

        return new PositionPnlSummary(sortedPositions, totalUnrealizedPnl, totalRealizedPnl);
    }

    private static (AssetPositionPnlDto Position, decimal UnrealizedPnl, decimal RealizedPnl) BuildAssetPosition(
        WalletBalance balance,
        Dictionary<string, decimal> priceMap,
        Dictionary<string, (decimal Qty, decimal CostUsdt, decimal RealizedPnl)> costTracker,
        decimal totalEquityUsdt)
    {
        decimal currentPrice = priceMap.TryGetValue(balance.Asset, out decimal price) ? price : 0m;
        decimal marketValue = balance.Total * currentPrice;
        decimal allocationPercent = totalEquityUsdt > 0m
            ? Math.Round((marketValue / totalEquityUsdt) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        decimal avgEntry = currentPrice;
        decimal realizedPnl = 0m;

        if (balance.Asset != "USDT" && costTracker.TryGetValue(balance.Asset, out (decimal Qty, decimal CostUsdt, decimal RealizedPnl) tracked))
        {
            realizedPnl = tracked.RealizedPnl;
            if (tracked.Qty > 0m)
            {
                avgEntry = tracked.CostUsdt / tracked.Qty;
            }
        }

        decimal unrealizedPnl = balance.Asset == "USDT"
            ? 0m
            : (currentPrice - avgEntry) * balance.Total;
        decimal costBasis = avgEntry * balance.Total;
        decimal unrealizedPercent = costBasis > 0m && balance.Asset != "USDT"
            ? Math.Round((unrealizedPnl / costBasis) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        AssetPositionPnlDto position = new(
            balance.Asset,
            balance.Total,
            Math.Round(avgEntry, 4, MidpointRounding.AwayFromZero),
            Math.Round(currentPrice, 4, MidpointRounding.AwayFromZero),
            Math.Round(marketValue, 2, MidpointRounding.AwayFromZero),
            Math.Round(unrealizedPnl, 2, MidpointRounding.AwayFromZero),
            unrealizedPercent,
            Math.Round(realizedPnl, 2, MidpointRounding.AwayFromZero),
            allocationPercent);

        return (position, unrealizedPnl, realizedPnl);
    }

    private readonly record struct TradeCostSummary(
        Dictionary<string, (decimal Qty, decimal CostUsdt, decimal RealizedPnl)> CostTracker,
        decimal TotalFeesUsdt,
        int ProfitableSellCount,
        int TotalSellCount);

    private readonly record struct PositionPnlSummary(
        List<AssetPositionPnlDto> Positions,
        decimal TotalUnrealizedPnl,
        decimal TotalRealizedPnl);

    private static List<EquityPointDto> BuildEquityCurve(decimal currentEquity, decimal totalPnl)
    {
        decimal baselineEquity = Math.Max(0m, currentEquity - totalPnl);
        string[] labels = ["D-6", "D-5", "D-4", "D-3", "D-2", "D-1", "Now"];
        decimal[] progressWeights = [0.0m, 0.18m, 0.12m, 0.42m, 0.65m, 0.84m, 1.0m];

        List<EquityPointDto> points = [];

        for (int i = 0; i < labels.Length; i++)
        {
            decimal equity = baselineEquity + (totalPnl * progressWeights[i]);

            points.Add(new EquityPointDto(labels[i], Math.Round(equity, 2, MidpointRounding.AwayFromZero)));
        }

        return points;
    }
}
