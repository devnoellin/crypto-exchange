using Microsoft.EntityFrameworkCore;
using CryptoExchange.Domain.Accounts;
using CryptoExchange.Domain.Automation;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Infrastructure.Persistence;

public sealed class ExchangeDbContext : DbContext
{
    public DbSet<UserAccount> Accounts => Set<UserAccount>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<WalletBalance> WalletBalances => Set<WalletBalance>();

    public DbSet<WalletLedger> WalletLedgers => Set<WalletLedger>();

    public DbSet<TradingPair> TradingPairs => Set<TradingPair>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Trade> Trades => Set<Trade>();

    public DbSet<Kline> Klines => Set<Kline>();

    public DbSet<GridBot> GridBots => Set<GridBot>();

    public DbSet<PriceAlert> PriceAlerts => Set<PriceAlert>();

    public ExchangeDbContext(DbContextOptions<ExchangeDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ExchangeDbContext).Assembly);
    }
}
