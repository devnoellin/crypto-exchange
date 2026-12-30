using System.ComponentModel.DataAnnotations;

namespace CryptoExchange.Application.Features.Wallets;

public sealed record WalletLockKey(Guid AccountId, string Asset);

public sealed record WalletBalanceDto(
    string Asset,
    decimal Available,
    decimal Locked,
    decimal Total,
    decimal EstimatedUsdtValue);

public sealed record WalletLedgerDto(
    Guid Id,
    string Asset,
    string TransactionType,
    decimal Amount,
    decimal AvailableAfter,
    decimal LockedAfter,
    string ReferenceId,
    DateTimeOffset CreatedAt);

public sealed record DepositRequest(
    [Required, StringLength(16)] string Asset,
    [Range(typeof(decimal), "0.00000001", "1000000000", ParseLimitsInInvariantCulture = true)] decimal? Amount);
