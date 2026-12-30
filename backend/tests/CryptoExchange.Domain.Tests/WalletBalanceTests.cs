using Xunit;
using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Domain.Tests;

public sealed class WalletBalanceTests
{
    [Fact]
    public void FreezeAndSettle_ShouldMaintainInvariantsAndIncrementOptimisticVersion()
    {
        Guid accountId = Guid.NewGuid();
        WalletBalance wallet = WalletBalance.Create(accountId, "USDT", 10_000m);
        Assert.Equal(1, wallet.Version);

        wallet.Freeze(2_500m);
        Assert.Equal(7_500m, wallet.Available);
        Assert.Equal(2_500m, wallet.Locked);
        Assert.Equal(10_000m, wallet.Total);
        Assert.Equal(2, wallet.Version);

        wallet.DebitLocked(2_000m);
        wallet.Unfreeze(500m);
        Assert.Equal(8_000m, wallet.Available);
        Assert.Equal(0m, wallet.Locked);
        Assert.Equal(4, wallet.Version);
    }

    [Fact]
    public void Freeze_WhenInsufficientAvailable_ShouldThrowInsufficientBalance()
    {
        WalletBalance wallet = WalletBalance.Create(Guid.NewGuid(), "BTC", 0.5m);

        DomainException ex = Assert.Throws<DomainException>(() => wallet.Freeze(0.6m));

        Assert.Equal(ErrorCodes.InsufficientBalance, ex.Code);
        Assert.Equal(0.5m, wallet.Available);
        Assert.Equal(0m, wallet.Locked);
        Assert.Equal(1, wallet.Version);
    }
}
