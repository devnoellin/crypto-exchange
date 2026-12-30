using Microsoft.EntityFrameworkCore;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Infrastructure.Persistence.Repositories;

public sealed class WalletRepository : IWalletRepository
{
    private readonly ExchangeDbContext _dbContext;

    public WalletRepository(ExchangeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<WalletBalance>> GetByAccountIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.WalletBalances
            .AsNoTracking()
            .Where(wallet => wallet.AccountId == accountId)
            .OrderBy(wallet => wallet.Asset)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// 依 (AccountId, Asset) 固定升冪排序後逐列執行 PostgreSQL SELECT ... FOR UPDATE 悲觀鎖，
    /// 確保任意多筆併發撮合/儲值/撤單皆以相同順序上鎖，從根本杜絕 Deadlock。
    /// </summary>
    public async Task<Dictionary<(Guid AccountId, string Asset), WalletBalance>> LockAndGetBalancesAsync(
        IEnumerable<WalletLockKey> lockKeys,
        CancellationToken cancellationToken = default)
    {
        List<WalletLockKey> sortedKeys = lockKeys
            .Select(key => new WalletLockKey(key.AccountId, key.Asset.Trim().ToUpperInvariant()))
            .Distinct()
            .OrderBy(key => key.AccountId)
            .ThenBy(key => key.Asset, StringComparer.Ordinal)
            .ToList();

        Dictionary<(Guid AccountId, string Asset), WalletBalance> result = [];

        foreach (WalletLockKey key in sortedKeys)
        {
            WalletBalance? lockedWallet = await _dbContext.WalletBalances
                .FromSqlInterpolated(
                    $"SELECT * FROM wallet_balances WHERE account_id = {key.AccountId} AND asset = {key.Asset} FOR UPDATE")
                .FirstOrDefaultAsync(cancellationToken);

            if (lockedWallet is null)
            {
                lockedWallet = WalletBalance.Create(key.AccountId, key.Asset, 0m);
                await _dbContext.WalletBalances.AddAsync(lockedWallet, cancellationToken);
            }

            result[(key.AccountId, key.Asset)] = lockedWallet;
        }

        return result;
    }

    public async Task AddRangeAsync(
        IEnumerable<WalletBalance> balances,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.WalletBalances.AddRangeAsync(balances, cancellationToken);
    }

    public async Task AddLedgerRangeAsync(
        IEnumerable<WalletLedger> ledgers,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.WalletLedgers.AddRangeAsync(ledgers, cancellationToken);
    }

    public async Task<IReadOnlyList<WalletLedger>> GetLedgersAsync(
        Guid accountId,
        string? asset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        IQueryable<WalletLedger> query = _dbContext.WalletLedgers
            .AsNoTracking()
            .Where(ledger => ledger.AccountId == accountId);

        if (!string.IsNullOrWhiteSpace(asset))
        {
            string normalizedAsset = asset.Trim().ToUpperInvariant();
            query = query.Where(ledger => ledger.Asset == normalizedAsset);
        }

        return await query
            .OrderByDescending(ledger => ledger.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
