using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Application.Features.Wallets;

public interface IWalletRepository
{
    Task<IReadOnlyList<WalletBalance>> GetByAccountIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 依 (AccountId, Asset) 固定升冪排序對 wallet_balances 執行 PostgreSQL SELECT ... FOR UPDATE 悲觀鎖，
    /// 避免多個交易交錯鎖定導致 Deadlock，並自動補建尚未存在的幣別錢包列。
    /// </summary>
    Task<Dictionary<(Guid AccountId, string Asset), WalletBalance>> LockAndGetBalancesAsync(
        IEnumerable<WalletLockKey> lockKeys,
        CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<WalletBalance> balances, CancellationToken cancellationToken = default);

    Task AddLedgerRangeAsync(IEnumerable<WalletLedger> ledgers, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WalletLedger>> GetLedgersAsync(
        Guid accountId,
        string? asset,
        int limit,
        CancellationToken cancellationToken = default);
}
