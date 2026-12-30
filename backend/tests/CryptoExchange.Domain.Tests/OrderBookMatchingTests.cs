using Xunit;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Orders.Matching;

namespace CryptoExchange.Domain.Tests;

public sealed class OrderBookMatchingTests
{
    [Fact]
    public void LimitBuy_ShouldMatchAsksByPriceThenTimePriority()
    {
        OrderBook orderBook = new("BTC_USDT", 96_000m);
        Guid sellerA = Guid.NewGuid();
        Guid sellerB = Guid.NewGuid();
        Guid buyer = Guid.NewGuid();

        Order askHigh = Order.CreateLimit(sellerA, "BTC_USDT", OrderSide.Sell, 96_200m, 1.0m);
        Order askLowFirst = Order.CreateLimit(sellerA, "BTC_USDT", OrderSide.Sell, 96_100m, 0.4m);
        Order askLowSecond = Order.CreateLimit(sellerB, "BTC_USDT", OrderSide.Sell, 96_100m, 0.6m);

        orderBook.RestoreOpenOrder(askHigh);
        orderBook.RestoreOpenOrder(askLowFirst);
        orderBook.RestoreOpenOrder(askLowSecond);

        Order incomingBuy = Order.CreateLimit(buyer, "BTC_USDT", OrderSide.Buy, 96_150m, 0.8m);
        MatchPlan plan = orderBook.SimulateMatch(buyer, OrderSide.Buy, OrderType.Limit, 96_150m, 0.8m);

        Assert.Equal(2, plan.Executions.Count);
        Assert.Equal(askLowFirst.Id, plan.Executions[0].MakerOrderId);
        Assert.Equal(0.4m, plan.Executions[0].Quantity);
        Assert.Equal(96_100m, plan.Executions[0].ExecutionPrice);

        Assert.Equal(askLowSecond.Id, plan.Executions[1].MakerOrderId);
        Assert.Equal(0.4m, plan.Executions[1].Quantity);
        Assert.Equal(0m, plan.RemainingQuantity);
        Assert.False(plan.ShouldRestOnBook);

        incomingBuy.ApplyFill(0.4m, 96_100m, 96_150m * 0.4m);
        incomingBuy.ApplyFill(0.4m, 96_100m, 96_150m * 0.4m);
        orderBook.ApplyMatchResult(incomingBuy, plan);

        OrderBookSnapshot snapshot = orderBook.GetSnapshot(10);
        Assert.Equal(96_100m, snapshot.LastPrice);
        Assert.Equal(2, snapshot.Asks.Count);
        Assert.Equal(0.2m, snapshot.Asks[0].Quantity);
    }

    [Fact]
    public void SimulateMatch_ShouldPreventSelfTrade()
    {
        OrderBook orderBook = new("ETH_USDT", 3_400m);
        Guid sameAccount = Guid.NewGuid();

        Order ownAsk = Order.CreateLimit(sameAccount, "ETH_USDT", OrderSide.Sell, 3_400m, 2.0m);
        orderBook.RestoreOpenOrder(ownAsk);

        MatchPlan plan = orderBook.SimulateMatch(sameAccount, OrderSide.Buy, OrderType.Limit, 3_450m, 1.0m);

        Assert.Empty(plan.Executions);
        Assert.Equal(1.0m, plan.RemainingQuantity);
        Assert.True(plan.ShouldRestOnBook);
    }

    [Fact]
    public void MementoRollback_ShouldRestoreOrderBookStateOnDbFailure()
    {
        OrderBook orderBook = new("SOL_USDT", 215m);
        Guid maker = Guid.NewGuid();
        Guid taker = Guid.NewGuid();

        Order ask = Order.CreateLimit(maker, "SOL_USDT", OrderSide.Sell, 216m, 5.0m);
        orderBook.RestoreOpenOrder(ask);

        OrderBookMemento memento = orderBook.CreateMemento();

        Order buyOrder = Order.CreateLimit(taker, "SOL_USDT", OrderSide.Buy, 216m, 5.0m);
        MatchPlan plan = orderBook.SimulateMatch(taker, OrderSide.Buy, OrderType.Limit, 216m, 5.0m);
        buyOrder.ApplyFill(5.0m, 216m, 216m * 5.0m);
        orderBook.ApplyMatchResult(buyOrder, plan);

        Assert.Empty(orderBook.GetSnapshot(10).Asks);

        // 模擬 PostgreSQL 交易 Rollback 後還原記憶體盤口
        orderBook.RestoreMemento(memento);

        OrderBookSnapshot restored = orderBook.GetSnapshot(10);
        Assert.Single(restored.Asks);
        Assert.Equal(216m, restored.Asks[0].Price);
        Assert.Equal(5.0m, restored.Asks[0].Quantity);
        Assert.Equal(215m, restored.LastPrice);
    }
}
