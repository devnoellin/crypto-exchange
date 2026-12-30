using CryptoExchange.Domain.Common;

namespace CryptoExchange.Domain.Wallets;

/// <summary>
/// 使用者單一幣別錢包聚合根。
/// 透過 Version 欄位實作樂觀鎖（Optimistic Concurrency Control），
/// 搭配資料庫層 SELECT ... FOR UPDATE 悲觀鎖，徹底防止併發資金污染。
/// </summary>
public sealed class WalletBalance : AggregateRoot
{
    public Guid AccountId { get; private set; }

    public string Asset { get; private set; } = string.Empty;

    public decimal Available { get; private set; }

    public decimal Locked { get; private set; }

    public decimal Total => Available + Locked;

    /// <summary>
    /// 樂觀鎖版本號，每次資金異動遞增，EF Core 更新時自動檢核版本一致性。
    /// </summary>
    public long Version { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private WalletBalance()
    {
    }

    private WalletBalance(Guid accountId, string asset, decimal initialAvailable, DateTimeOffset? utcNow = null)
    {
        Id = Guid.NewGuid();
        AccountId = accountId;
        Asset = asset;
        Available = initialAvailable;
        Locked = 0m;
        Version = 1;
        UpdatedAt = utcNow ?? DateTimeOffset.UtcNow;
    }

    public static WalletBalance Create(
        Guid accountId,
        string asset,
        decimal initialAvailable = 0m,
        DateTimeOffset? utcNow = null)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "帳號 ID 不可為空");
        }

        string normalizedAsset = asset.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(normalizedAsset))
        {
            throw new DomainException(ErrorCodes.ValidationError, "幣別代碼不可為空");
        }

        if (initialAvailable < 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "初始餘額不可為負數");
        }

        return new WalletBalance(accountId, normalizedAsset, initialAvailable, utcNow);
    }

    public void Deposit(decimal amount, DateTimeOffset? utcNow = null)
    {
        EnsurePositiveAmount(amount, "儲值金額必須大於 0");
        Available += amount;
        TouchVersion(utcNow);
    }

    public void Freeze(decimal amount, DateTimeOffset? utcNow = null)
    {
        EnsurePositiveAmount(amount, "凍結金額必須大於 0");

        if (Available < amount)
        {
            throw new DomainException(
                ErrorCodes.InsufficientBalance,
                $"{Asset} 可用餘額不足（需要 {amount:0.########}，目前可用 {Available:0.########}）");
        }

        Available -= amount;
        Locked += amount;
        TouchVersion(utcNow);
    }

    public void Unfreeze(decimal amount, DateTimeOffset? utcNow = null)
    {
        EnsurePositiveAmount(amount, "解凍金額必須大於 0");

        if (Locked < amount)
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                $"{Asset} 凍結餘額不足以解凍（要求 {amount:0.########}，目前凍結 {Locked:0.########}）");
        }

        Locked -= amount;
        Available += amount;
        TouchVersion(utcNow);
    }

    public void DebitLocked(decimal amount, DateTimeOffset? utcNow = null)
    {
        EnsurePositiveAmount(amount, "扣款金額必須大於 0");

        if (Locked < amount)
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                $"{Asset} 凍結餘額不足以交割扣款（要求 {amount:0.########}，目前凍結 {Locked:0.########}）");
        }

        Locked -= amount;
        TouchVersion(utcNow);
    }

    public void Credit(decimal amount, DateTimeOffset? utcNow = null)
    {
        EnsurePositiveAmount(amount, "入帳金額必須大於 0");
        Available += amount;
        TouchVersion(utcNow);
    }

    private void TouchVersion(DateTimeOffset? utcNow = null)
    {
        Version += 1;
        UpdatedAt = utcNow ?? DateTimeOffset.UtcNow;
    }

    private static void EnsurePositiveAmount(decimal amount, string errorMessage)
    {
        if (amount <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, errorMessage);
        }
    }
}
