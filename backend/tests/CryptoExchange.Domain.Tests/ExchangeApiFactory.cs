using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using CryptoExchange.Application.Features.Accounts;
using CryptoExchange.Application.Features.Alerts;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Orders;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Accounts;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Domain.Tests;

internal sealed class ExchangeApiFactory : WebApplicationFactory<Program>
{
    private const string TestJwtSecret = "CryptoExchangeIntegrationTestSecretKey_AtLeast32BytesLong_2026!";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Simulation:EnableMarketMaker", "false");
        builder.UseSetting("Jwt:SecretKey", TestJwtSecret);
        builder.UseSetting("Jwt:Issuer", "CryptoExchange.Test");
        builder.UseSetting("Jwt:Audience", "CryptoExchange.TestClient");
        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            Dictionary<string, string?> overrides = new()
            {
                ["Simulation:EnableMarketMaker"] = "false",
                ["Jwt:SecretKey"] = TestJwtSecret,
                ["Jwt:Issuer"] = "CryptoExchange.Test",
                ["Jwt:Audience"] = "CryptoExchange.TestClient"
            };

            configBuilder.AddInMemoryCollection(overrides);
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IAccountRepository>();
            services.RemoveAll<IRefreshTokenRepository>();
            services.RemoveAll<IWalletRepository>();
            services.RemoveAll<IMarketRepository>();
            services.RemoveAll<IUnitOfWork>();
            services.RemoveAll<IMarketBroadcaster>();

            services.AddSingleton<IAccountRepository, InMemoryAccountRepository>();
            services.AddSingleton<IRefreshTokenRepository, InMemoryRefreshTokenRepository>();
            services.AddSingleton<IWalletRepository, InMemoryWalletRepository>();
            services.AddSingleton<IMarketRepository, InMemoryMarketRepository>();
            services.AddSingleton<IUnitOfWork, InMemoryUnitOfWork>();
            services.AddSingleton<IMarketBroadcaster, NoOpMarketBroadcaster>();
        });
    }

    private sealed class InMemoryAccountRepository : IAccountRepository
    {
        private readonly ConcurrentDictionary<Guid, UserAccount> _accountsById = new();

        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _accountsById.TryGetValue(id, out UserAccount? account);

            return Task.FromResult(account);
        }

        public Task<UserAccount?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        {
            UserAccount? account = _accountsById.Values.FirstOrDefault(
                item => string.Equals(item.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(account);
        }

        public Task AddAsync(UserAccount account, CancellationToken cancellationToken = default)
        {
            _accountsById[account.Id] = account;

            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryRefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly ConcurrentDictionary<string, RefreshToken> _tokensByHash = new();

        public Task<RefreshToken?> FindByTokenHashAsync(
            string tokenHash,
            CancellationToken cancellationToken = default)
        {
            _tokensByHash.TryGetValue(tokenHash, out RefreshToken? token);

            return Task.FromResult(token);
        }

        public Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
        {
            _tokensByHash[refreshToken.TokenHash] = refreshToken;

            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryWalletRepository : IWalletRepository
    {
        private readonly ConcurrentDictionary<(Guid AccountId, string Asset), WalletBalance> _balances = new();
        private readonly ConcurrentBag<WalletLedger> _ledgers = [];

        public Task<IReadOnlyList<WalletBalance>> GetByAccountIdAsync(
            Guid accountId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WalletBalance> result = _balances
                .Where(pair => pair.Key.AccountId == accountId)
                .Select(pair => pair.Value)
                .ToList();

            return Task.FromResult(result);
        }

        public Task<Dictionary<(Guid AccountId, string Asset), WalletBalance>> LockAndGetBalancesAsync(
            IEnumerable<WalletLockKey> lockKeys,
            CancellationToken cancellationToken = default)
        {
            Dictionary<(Guid AccountId, string Asset), WalletBalance> result = [];

            foreach (WalletLockKey lockKey in lockKeys)
            {
                if (_balances.TryGetValue((lockKey.AccountId, lockKey.Asset), out WalletBalance? balance))
                {
                    result[(lockKey.AccountId, lockKey.Asset)] = balance;
                }
            }

            return Task.FromResult(result);
        }

        public Task AddRangeAsync(IEnumerable<WalletBalance> balances, CancellationToken cancellationToken = default)
        {
            foreach (WalletBalance balance in balances)
            {
                _balances[(balance.AccountId, balance.Asset)] = balance;
            }

            return Task.CompletedTask;
        }

        public Task AddLedgerRangeAsync(IEnumerable<WalletLedger> ledgers, CancellationToken cancellationToken = default)
        {
            foreach (WalletLedger ledger in ledgers)
            {
                _ledgers.Add(ledger);
            }

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<WalletLedger>> GetLedgersAsync(
            Guid accountId,
            string? asset,
            int limit,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WalletLedger> result = _ledgers
                .Where(ledger => ledger.AccountId == accountId
                    && (string.IsNullOrWhiteSpace(asset) || string.Equals(ledger.Asset, asset, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(ledger => ledger.CreatedAt)
                .Take(limit)
                .ToList();

            return Task.FromResult(result);
        }
    }

    private sealed class InMemoryMarketRepository : IMarketRepository
    {
        private readonly IReadOnlyList<TradingPair> _pairs =
        [
            TradingPair.Create("BTC_USDT", "BTC", "USDT", 96_500.00m, 2, 5, 0.00010m),
            TradingPair.Create("ETH_USDT", "ETH", "USDT", 3_420.00m, 2, 4, 0.0010m)
        ];

        public Task<IReadOnlyList<TradingPair>> GetActivePairsAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_pairs);
        }

        public Task<TradingPair?> FindPairAsync(string symbol, CancellationToken cancellationToken = default)
        {
            TradingPair? matched = _pairs.FirstOrDefault(
                pair => string.Equals(pair.Symbol, symbol, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(matched);
        }

        public Task<IReadOnlyList<Trade>> GetRecentTradesAsync(
            string symbol,
            int limit,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Trade>>([]);
        }

        public Task<IReadOnlyList<Trade>> GetTradesSinceAsync(
            DateTimeOffset sinceUtc,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Trade>>([]);
        }

        public Task<IReadOnlyList<Trade>> GetUserTradesAsync(
            Guid accountId,
            string? symbol,
            int limit,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Trade>>([]);
        }

        public Task AddTradesAsync(IEnumerable<Trade> trades, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Kline>> GetKlinesAsync(
            string symbol,
            string interval,
            int limit,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Kline>>([]);
        }

        public Task<List<Kline>> UpsertKlinesForTradesAsync(
            string symbol,
            IReadOnlyList<Trade> trades,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new List<Kline>());
        }
    }

    private sealed class InMemoryUnitOfWork : IUnitOfWork
    {
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(1);
        }

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public void ClearChangeTracker()
        {
        }
    }

    private sealed class NoOpMarketBroadcaster : IMarketBroadcaster
    {
        public Task BroadcastTickerAsync(TickerDto ticker, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task BroadcastOrderBookAsync(OrderBookDto orderBook, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task BroadcastTradeAsync(MarketTradeDto trade, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task BroadcastKlineAsync(KlineUpdateDto klineUpdate, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task NotifyUserOrderAsync(Guid accountId, OrderDto order, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task NotifyUserBalancesAsync(
            Guid accountId,
            IReadOnlyList<WalletBalanceDto> balances,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task NotifyPriceAlertTriggeredAsync(
            Guid accountId,
            PriceAlertDto alert,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
