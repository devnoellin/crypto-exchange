namespace CryptoExchange.Domain.Wallets;

public sealed class WalletLedger
{
    public Guid Id { get; private set; }

    public Guid AccountId { get; private set; }

    public string Asset { get; private set; } = string.Empty;

    public WalletTransactionType TransactionType { get; private set; }

    public decimal Amount { get; private set; }

    public decimal AvailableAfter { get; private set; }

    public decimal LockedAfter { get; private set; }

    public string ReferenceId { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    private WalletLedger()
    {
    }

    public static WalletLedger Record(
        Guid accountId,
        string asset,
        WalletTransactionType transactionType,
        decimal amount,
        decimal availableAfter,
        decimal lockedAfter,
        string referenceId,
        DateTimeOffset? utcNow = null)
    {
        return new WalletLedger
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Asset = asset.ToUpperInvariant(),
            TransactionType = transactionType,
            Amount = amount,
            AvailableAfter = availableAfter,
            LockedAfter = lockedAfter,
            ReferenceId = referenceId,
            CreatedAt = utcNow ?? DateTimeOffset.UtcNow
        };
    }
}
