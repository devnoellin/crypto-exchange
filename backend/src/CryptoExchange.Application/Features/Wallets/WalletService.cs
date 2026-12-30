using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders.Matching;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Application.Features.Wallets;

public sealed class WalletService
{
    private const int MaxConcurrencyRetries = 3;
    private const decimal MaxDepositMultiplier = 10m;

    private static readonly IReadOnlyDictionary<string, decimal> DefaultDepositAmounts =
        new Dictionary<string, decimal>
        {
            ["USDT"] = 10_000m,
            ["BTC"] = 0.2m,
            ["ETH"] = 2m,
            ["SOL"] = 20m,
            ["BNB"] = 10m,
            ["DOGE"] = 5_000m
        };

    private readonly IWalletRepository _walletRepository;
    private readonly IMarketRepository _marketRepository;
    private readonly IOrderBookEngine _orderBookEngine;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMarketBroadcaster _marketBroadcaster;
    private readonly TimeProvider _timeProvider;

    public WalletService(
        IWalletRepository walletRepository,
        IMarketRepository marketRepository,
        IOrderBookEngine orderBookEngine,
        IUnitOfWork unitOfWork,
        IMarketBroadcaster marketBroadcaster,
        TimeProvider timeProvider)
    {
        _walletRepository = walletRepository;
        _marketRepository = marketRepository;
        _orderBookEngine = orderBookEngine;
        _unitOfWork = unitOfWork;
        _marketBroadcaster = marketBroadcaster;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<WalletBalanceDto>> GetBalancesAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<WalletBalance> balances = await _walletRepository.GetByAccountIdAsync(accountId, cancellationToken);
        Dictionary<string, decimal> usdtPriceMap = await BuildUsdtPriceMapAsync(cancellationToken);

        return balances
            .OrderByDescending(balance => EstimateUsdtValue(balance.Asset, balance.Total, usdtPriceMap))
            .Select(balance => MapBalanceDto(balance, usdtPriceMap))
            .ToList();
    }

    public async Task<IReadOnlyList<WalletLedgerDto>> GetLedgersAsync(
        Guid accountId,
        string? asset,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        int clampedLimit = Math.Clamp(limit, 1, 200);
        IReadOnlyList<WalletLedger> ledgers = await _walletRepository.GetLedgersAsync(
            accountId,
            asset,
            clampedLimit,
            cancellationToken);

        return ledgers
            .Select(ledger => new WalletLedgerDto(
                ledger.Id,
                ledger.Asset,
                ledger.TransactionType.ToString(),
                ledger.Amount,
                ledger.AvailableAfter,
                ledger.LockedAfter,
                ledger.ReferenceId,
                ledger.CreatedAt))
            .ToList();
    }

    /// <summary>
    /// 儲值入金：使用 PostgreSQL 悲觀鎖 (FOR UPDATE) + 樂觀鎖 (Version) + 有限重試，
    /// 避免與下單併發時造成餘額覆寫污染。
    /// </summary>
    public async Task<WalletBalanceDto> DepositAsync(
        Guid accountId,
        DepositRequest request,
        CancellationToken cancellationToken = default)
    {
        (string normalizedAsset, decimal depositAmount) = ResolveDepositRequest(request);

        for (int attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            try
            {
                return await ExecuteDepositTransactionAsync(
                    accountId,
                    normalizedAsset,
                    depositAmount,
                    cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < MaxConcurrencyRetries)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                _unitOfWork.ClearChangeTracker();
                await Task.Delay(TimeSpan.FromMilliseconds(attempt * 30), _timeProvider, cancellationToken);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        throw new DomainException(ErrorCodes.ConcurrencyConflict, "資金異動併發衝突，請稍後重試", 409);
    }

    public async Task<Dictionary<string, decimal>> BuildUsdtPriceMapAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, decimal> priceMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["USDT"] = 1m
        };
        IReadOnlyList<TradingPair> pairs = await _marketRepository.GetActivePairsAsync(cancellationToken);

        foreach (TradingPair pair in pairs)
        {
            if (pair.QuoteAsset != "USDT")
            {
                continue;
            }

            decimal lastPrice = pair.InitialPrice;

            if (_orderBookEngine.TryGetOrderBook(pair.Symbol, out OrderBook? orderBook) && orderBook is not null)
            {
                lastPrice = orderBook.LastPrice;
            }

            priceMap[pair.BaseAsset] = lastPrice;
        }

        return priceMap;
    }

    public static WalletBalanceDto MapBalanceDto(
        WalletBalance balance,
        IReadOnlyDictionary<string, decimal> usdtPriceMap)
    {
        decimal estimatedUsdt = EstimateUsdtValue(balance.Asset, balance.Total, usdtPriceMap);

        return new WalletBalanceDto(
            balance.Asset,
            balance.Available,
            balance.Locked,
            balance.Total,
            Math.Round(estimatedUsdt, 2, MidpointRounding.AwayFromZero));
    }

    private static (string NormalizedAsset, decimal DepositAmount) ResolveDepositRequest(DepositRequest request)
    {
        string normalizedAsset = request.Asset.Trim().ToUpperInvariant();

        if (!DefaultDepositAmounts.TryGetValue(normalizedAsset, out decimal defaultAmount))
        {
            throw new DomainException(ErrorCodes.ValidationError, $"不支援儲值幣別：{normalizedAsset}");
        }

        decimal depositAmount = request.Amount.HasValue && request.Amount.Value > 0m
            ? request.Amount.Value
            : defaultAmount;
        decimal maxSingleDeposit = defaultAmount * MaxDepositMultiplier;

        if (depositAmount > maxSingleDeposit)
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                $"單次儲值上限為 {maxSingleDeposit:0.####} {normalizedAsset}");
        }

        return (normalizedAsset, depositAmount);
    }

    private async Task<WalletBalanceDto> ExecuteDepositTransactionAsync(
        Guid accountId,
        string normalizedAsset,
        decimal depositAmount,
        CancellationToken cancellationToken)
    {
        Dictionary<(Guid AccountId, string Asset), WalletBalance> lockedBalances =
            await _walletRepository.LockAndGetBalancesAsync(
                [new WalletLockKey(accountId, normalizedAsset)],
                cancellationToken);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        WalletBalance wallet = lockedBalances[(accountId, normalizedAsset)];

        wallet.Deposit(depositAmount, now);

        WalletLedger ledger = WalletLedger.Record(
            accountId,
            normalizedAsset,
            WalletTransactionType.Deposit,
            depositAmount,
            wallet.Available,
            wallet.Locked,
            $"DEPOSIT:{Guid.NewGuid():N}",
            now);

        await _walletRepository.AddLedgerRangeAsync([ledger], cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _unitOfWork.CommitTransactionAsync(cancellationToken);

        Dictionary<string, decimal> usdtPriceMap = await BuildUsdtPriceMapAsync(cancellationToken);
        WalletBalanceDto balanceDto = MapBalanceDto(wallet, usdtPriceMap);

        await _marketBroadcaster.NotifyUserBalancesAsync(accountId, [balanceDto], cancellationToken);

        return balanceDto;
    }

    private static decimal EstimateUsdtValue(
        string asset,
        decimal totalQuantity,
        IReadOnlyDictionary<string, decimal> usdtPriceMap)
    {
        if (!usdtPriceMap.TryGetValue(asset, out decimal unitPrice))
        {
            return 0m;
        }

        return totalQuantity * unitPrice;
    }
}
