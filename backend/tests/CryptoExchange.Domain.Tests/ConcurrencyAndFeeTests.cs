using Xunit;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Orders.Matching;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Domain.Tests;

public sealed class ConcurrencyAndFeeTests
{
    [Fact]
    public async Task ConcurrentOrderMatching_WithSymbolLock_ShouldPreserveExactFundsAndFees()
    {
        const decimal unitPrice = 100m;
        const decimal orderQty = 1m;
        const int concurrentTrades = 25;

        Guid sellerId = Guid.NewGuid();
        Guid buyerId = Guid.NewGuid();

        WalletBalance sellerBase = WalletBalance.Create(sellerId, "SOL", 100m);
        WalletBalance sellerQuote = WalletBalance.Create(sellerId, "USDT", 0m);
        WalletBalance buyerQuote = WalletBalance.Create(buyerId, "USDT", 10_000m);
        WalletBalance buyerBase = WalletBalance.Create(buyerId, "SOL", 0m);

        OrderBook orderBook = new("SOL_USDT", unitPrice);
        SemaphoreSlim symbolLock = new(1, 1);

        // 賣方預先掛 25 筆 1 SOL @ 100 USDT
        for (int i = 0; i < concurrentTrades; i++)
        {
            sellerBase.Freeze(orderQty);
            Order ask = Order.CreateLimit(sellerId, "SOL_USDT", OrderSide.Sell, unitPrice, orderQty);
            orderBook.RestoreOpenOrder(ask);
        }

        decimal totalCollectedBaseFees = 0m;
        decimal totalCollectedQuoteFees = 0m;

        // 模擬 25 條執行緒同時併發吃單，驗證序列化鎖與樂觀鎖版本推進無資金污染
        Task[] tasks = Enumerable.Range(0, concurrentTrades).Select(_ => Task.Run(async () =>
        {
            await symbolLock.WaitAsync();

            try
            {
                buyerQuote.Freeze(unitPrice * orderQty);
                Order buyOrder = Order.CreateLimit(buyerId, "SOL_USDT", OrderSide.Buy, unitPrice, orderQty);
                MatchPlan plan = orderBook.SimulateMatch(buyerId, OrderSide.Buy, OrderType.Limit, unitPrice, orderQty);

                Assert.Single(plan.Executions);
                MatchExecution exec = plan.Executions[0];
                decimal quoteAmount = exec.ExecutionPrice * exec.Quantity;

                decimal buyerFee = Math.Round(exec.Quantity * Trade.DefaultFeeRate, 8, MidpointRounding.AwayFromZero);
                decimal sellerFee = Math.Round(quoteAmount * Trade.DefaultFeeRate, 8, MidpointRounding.AwayFromZero);

                buyerQuote.DebitLocked(quoteAmount);
                buyerBase.Credit(exec.Quantity - buyerFee);
                sellerBase.DebitLocked(exec.Quantity);
                sellerQuote.Credit(quoteAmount - sellerFee);

                totalCollectedBaseFees += buyerFee;
                totalCollectedQuoteFees += sellerFee;

                buyOrder.ApplyFill(exec.Quantity, exec.ExecutionPrice, quoteAmount);
                orderBook.ApplyMatchResult(buyOrder, plan);
            }
            finally
            {
                symbolLock.Release();
            }
        })).ToArray();

        await Task.WhenAll(tasks);

        // 驗證：盤口清空、資產總量 + 平台手續費完全守恆（零污染、零誤差）
        Assert.Empty(orderBook.GetSnapshot(30).Asks);
        Assert.Equal(100m, sellerBase.Total + buyerBase.Total + totalCollectedBaseFees);
        Assert.Equal(10_000m, buyerQuote.Total + sellerQuote.Total + totalCollectedQuoteFees);
        Assert.Equal(0.025m, totalCollectedBaseFees);
        Assert.Equal(2.5m, totalCollectedQuoteFees);
        Assert.Equal(0m, sellerBase.Locked);
        Assert.Equal(0m, buyerQuote.Locked);
        Assert.True(buyerQuote.Version > concurrentTrades);
    }
}
