using Xunit;
using CryptoExchange.Domain.Automation;
using CryptoExchange.Domain.Orders;

namespace CryptoExchange.Domain.Tests;

public sealed class StopLimitAndGridBotTests
{
    [Fact]
    public void StopLimitOrder_ShouldEvaluateTriggerDirectionAndActivateProperly()
    {
        Order takeProfitSell = Order.CreateStopLimit(
            Guid.NewGuid(),
            "BTC_USDT",
            OrderSide.Sell,
            stopPrice: 98_000m,
            limitPrice: 97_950m,
            quantity: 0.1m,
            currentMarketPrice: 96_500m);

        Assert.Equal(OrderStatus.PendingTrigger, takeProfitSell.Status);
        Assert.Equal(TriggerDirection.Above, takeProfitSell.TriggerDirection);
        Assert.False(takeProfitSell.ShouldTrigger(97_999m));
        Assert.True(takeProfitSell.ShouldTrigger(98_000m));

        takeProfitSell.ActivateTrigger();
        Assert.Equal(OrderStatus.Open, takeProfitSell.Status);

        Order stopLossSell = Order.CreateStopLimit(
            Guid.NewGuid(),
            "BTC_USDT",
            OrderSide.Sell,
            stopPrice: 94_000m,
            limitPrice: 93_900m,
            quantity: 0.2m,
            currentMarketPrice: 96_500m);

        Assert.Equal(TriggerDirection.Below, stopLossSell.TriggerDirection);
        Assert.False(stopLossSell.ShouldTrigger(94_500m));
        Assert.True(stopLossSell.ShouldTrigger(93_800m));

        decimal refund = stopLossSell.Cancel();
        Assert.Equal(0.2m, refund);
        Assert.Equal(OrderStatus.Cancelled, stopLossSell.Status);
    }

    [Fact]
    public void GridBot_ShouldCaptureArbitrageProfitOnGridCrossingsAndReleaseCapitalOnStop()
    {
        GridBot bot = GridBot.Create(
            Guid.NewGuid(),
            "BTC_USDT",
            lowerPrice: 90_000m,
            upperPrice: 100_000m,
            gridCount: 10,
            investmentUsdt: 5_000m,
            currentMarketPrice: 95_000m);

        Assert.Equal(GridBotStatus.Running, bot.Status);
        Assert.Equal(1_000m, bot.GridStep);

        decimal profit1 = bot.EvaluatePriceTick(96_500m);
        Assert.True(profit1 > 0m);
        Assert.Equal(1, bot.CompletedArbitrages);

        decimal profit2 = bot.EvaluatePriceTick(94_200m);
        Assert.True(profit2 > 0m);
        Assert.Equal(3, bot.CompletedArbitrages);
        Assert.Equal(profit1 + profit2, bot.RealizedProfitUsdt);

        decimal released = bot.Stop();
        Assert.Equal(5_000m, released);
        Assert.Equal(GridBotStatus.Stopped, bot.Status);
        Assert.Equal(0m, bot.EvaluatePriceTick(98_000m));
    }

    [Fact]
    public void PriceAlert_ShouldTriggerOnlyOnceWhenCrossingCondition()
    {
        PriceAlert aboveAlert = PriceAlert.Create(
            Guid.NewGuid(),
            "BTC_USDT",
            AlertCondition.Above,
            98_000m,
            "突破關鍵壓力");

        Assert.False(aboveAlert.ShouldTrigger(97_500m));
        Assert.True(aboveAlert.ShouldTrigger(98_050m));

        aboveAlert.MarkTriggered(98_050m);
        Assert.True(aboveAlert.IsTriggered);
        Assert.Equal(98_050m, aboveAlert.TriggeredPrice);
        Assert.False(aboveAlert.ShouldTrigger(99_000m));
    }
}
