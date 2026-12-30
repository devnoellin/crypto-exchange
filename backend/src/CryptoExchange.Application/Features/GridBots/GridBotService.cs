using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Automation;
using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Markets;
using CryptoExchange.Domain.Orders.Matching;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Application.Features.GridBots;

public sealed class GridBotService
{
    private const int MaxConcurrencyRetries = 3;

    private readonly IGridBotRepository _gridBotRepository;
    private readonly IMarketRepository _marketRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IOrderBookEngine _orderBookEngine;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMarketBroadcaster _marketBroadcaster;
    private readonly WalletService _walletService;
    private readonly TimeProvider _timeProvider;

    public GridBotService(
        IGridBotRepository gridBotRepository,
        IMarketRepository marketRepository,
        IWalletRepository walletRepository,
        IOrderBookEngine orderBookEngine,
        IUnitOfWork unitOfWork,
        IMarketBroadcaster marketBroadcaster,
        WalletService walletService,
        TimeProvider timeProvider)
    {
        _gridBotRepository = gridBotRepository;
        _marketRepository = marketRepository;
        _walletRepository = walletRepository;
        _orderBookEngine = orderBookEngine;
        _unitOfWork = unitOfWork;
        _marketBroadcaster = marketBroadcaster;
        _walletService = walletService;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<GridBotDto>> GetUserBotsAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<GridBot> bots = await _gridBotRepository.GetByAccountIdAsync(accountId, cancellationToken);

        return bots.Select(MapBotDto).ToList();
    }

    public async Task<GridBotDto> CreateBotAsync(
        Guid accountId,
        CreateGridBotRequest request,
        CancellationToken cancellationToken = default)
    {
        TradingPair pair = await LoadActivePairAsync(request.Symbol, cancellationToken);
        decimal currentPrice = ResolveCurrentMarketPrice(pair);

        return await ExecuteWithConcurrencyRetryAsync(
            () => ExecuteCreateBotTransactionAsync(accountId, pair, request, currentPrice, cancellationToken),
            "建立量化策略併發衝突，請重試",
            cancellationToken);
    }

    public async Task<GridBotDto> StopBotAsync(
        Guid accountId,
        Guid botId,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteWithConcurrencyRetryAsync(
            () => ExecuteStopBotTransactionAsync(accountId, botId, cancellationToken),
            "停止量化策略併發衝突，請重試",
            cancellationToken);
    }

    public async Task EvaluateRunningBotsAsync(
        string symbol,
        decimal latestPrice,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<GridBot> runningBots = await _gridBotRepository.GetRunningBySymbolAsync(symbol, cancellationToken);

        if (runningBots.Count == 0)
        {
            return;
        }

        foreach (GridBot botSnapshot in runningBots)
        {
            await EvaluateSingleBotTickAsync(botSnapshot.Id, latestPrice, cancellationToken);
        }
    }

    public static GridBotDto MapBotDto(GridBot bot)
    {
        decimal profitPercent = bot.InvestmentUsdt > 0m
            ? Math.Round((bot.RealizedProfitUsdt / bot.InvestmentUsdt) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        return new GridBotDto(
            bot.Id,
            bot.Symbol,
            bot.LowerPrice,
            bot.UpperPrice,
            bot.GridCount,
            Math.Round(bot.GridStep, 4, MidpointRounding.AwayFromZero),
            bot.InvestmentUsdt,
            bot.Status.ToString(),
            bot.CompletedArbitrages,
            Math.Round(bot.RealizedProfitUsdt, 4, MidpointRounding.AwayFromZero),
            profitPercent,
            bot.CreatedAt,
            bot.StoppedAt);
    }

    private async Task<TradingPair> LoadActivePairAsync(string symbol, CancellationToken cancellationToken)
    {
        string normalizedSymbol = symbol.Trim().ToUpperInvariant();
        TradingPair? pair = await _marketRepository.FindPairAsync(normalizedSymbol, cancellationToken);

        if (pair is null || !pair.IsActive)
        {
            throw new DomainException(ErrorCodes.SymbolNotFound, $"找不到交易對：{normalizedSymbol}", 404);
        }

        return pair;
    }

    private decimal ResolveCurrentMarketPrice(TradingPair pair)
    {
        if (_orderBookEngine.TryGetOrderBook(pair.Symbol, out OrderBook? orderBook) && orderBook is not null)
        {
            return orderBook.LastPrice;
        }

        return pair.InitialPrice;
    }

    private async Task<GridBotDto> ExecuteWithConcurrencyRetryAsync(
        Func<Task<GridBotDto>> transactionAction,
        string conflictMessage,
        CancellationToken cancellationToken)
    {
        for (int attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            try
            {
                return await transactionAction();
            }
            catch (ConcurrencyConflictException) when (attempt < MaxConcurrencyRetries)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                _unitOfWork.ClearChangeTracker();
                await Task.Delay(TimeSpan.FromMilliseconds(attempt * 25), _timeProvider, cancellationToken);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        throw new DomainException(ErrorCodes.ConcurrencyConflict, conflictMessage, 409);
    }

    private async Task<GridBotDto> ExecuteCreateBotTransactionAsync(
        Guid accountId,
        TradingPair pair,
        CreateGridBotRequest request,
        decimal currentPrice,
        CancellationToken cancellationToken)
    {
        Dictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets =
            await _walletRepository.LockAndGetBalancesAsync(
                [new WalletLockKey(accountId, pair.QuoteAsset)],
                cancellationToken);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        WalletBalance quoteWallet = lockedWallets[(accountId, pair.QuoteAsset)];
        GridBot bot = GridBot.Create(
            accountId,
            pair.Symbol,
            pair.RoundPrice(request.LowerPrice),
            pair.RoundPrice(request.UpperPrice),
            request.GridCount,
            request.InvestmentUsdt,
            currentPrice,
            now);

        quoteWallet.Freeze(bot.InvestmentUsdt, now);

        WalletLedger ledger = WalletLedger.Record(
            accountId,
            pair.QuoteAsset,
            WalletTransactionType.GridBotFreeze,
            bot.InvestmentUsdt,
            quoteWallet.Available,
            quoteWallet.Locked,
            $"GRID:{bot.Id:N}",
            now);

        await _gridBotRepository.AddAsync(bot, cancellationToken);
        await _walletRepository.AddLedgerRangeAsync([ledger], cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _unitOfWork.CommitTransactionAsync(cancellationToken);

        await NotifyQuoteBalanceAsync(accountId, quoteWallet, cancellationToken);

        return MapBotDto(bot);
    }

    private async Task<GridBotDto> ExecuteStopBotTransactionAsync(
        Guid accountId,
        Guid botId,
        CancellationToken cancellationToken)
    {
        _unitOfWork.ClearChangeTracker();

        GridBot? bot = await _gridBotRepository.FindByIdForUpdateAsync(botId, cancellationToken);

        if (bot is null || bot.AccountId != accountId)
        {
            throw new DomainException(ErrorCodes.OrderNotFound, "找不到該量化策略", 404);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        decimal releaseUsdt = bot.Stop(now);
        Dictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets =
            await _walletRepository.LockAndGetBalancesAsync(
                [new WalletLockKey(accountId, "USDT")],
                cancellationToken);
        WalletBalance quoteWallet = lockedWallets[(accountId, "USDT")];

        quoteWallet.Unfreeze(releaseUsdt, now);

        WalletLedger ledger = WalletLedger.Record(
            accountId,
            "USDT",
            WalletTransactionType.GridBotUnfreeze,
            releaseUsdt,
            quoteWallet.Available,
            quoteWallet.Locked,
            $"GRID:{bot.Id:N}",
            now);

        await _walletRepository.AddLedgerRangeAsync([ledger], cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _unitOfWork.CommitTransactionAsync(cancellationToken);

        await NotifyQuoteBalanceAsync(accountId, quoteWallet, cancellationToken);

        return MapBotDto(bot);
    }

    private async Task EvaluateSingleBotTickAsync(
        Guid botId,
        decimal latestPrice,
        CancellationToken cancellationToken)
    {
        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            _unitOfWork.ClearChangeTracker();

            GridBot? lockedBot = await _gridBotRepository.FindByIdForUpdateAsync(botId, cancellationToken);

            if (lockedBot is null || lockedBot.Status != GridBotStatus.Running)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);

                return;
            }

            decimal profit = lockedBot.EvaluatePriceTick(latestPrice);

            if (profit <= 0m)
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                return;
            }

            WalletBalance quoteWallet = await CreditBotProfitAsync(lockedBot, profit, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
            await NotifyQuoteBalanceAsync(lockedBot.AccountId, quoteWallet, cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
        }
    }

    private async Task<WalletBalance> CreditBotProfitAsync(
        GridBot lockedBot,
        decimal profit,
        CancellationToken cancellationToken)
    {
        Dictionary<(Guid AccountId, string Asset), WalletBalance> lockedWallets =
            await _walletRepository.LockAndGetBalancesAsync(
                [new WalletLockKey(lockedBot.AccountId, "USDT")],
                cancellationToken);
        WalletBalance quoteWallet = lockedWallets[(lockedBot.AccountId, "USDT")];

        DateTimeOffset now = _timeProvider.GetUtcNow();

        quoteWallet.Credit(profit, now);

        WalletLedger ledger = WalletLedger.Record(
            lockedBot.AccountId,
            "USDT",
            WalletTransactionType.GridBotProfit,
            profit,
            quoteWallet.Available,
            quoteWallet.Locked,
            $"GRID:{lockedBot.Id:N}",
            now);

        await _walletRepository.AddLedgerRangeAsync([ledger], cancellationToken);

        return quoteWallet;
    }

    private async Task NotifyQuoteBalanceAsync(
        Guid accountId,
        WalletBalance quoteWallet,
        CancellationToken cancellationToken)
    {
        Dictionary<string, decimal> priceMap = await _walletService.BuildUsdtPriceMapAsync(cancellationToken);

        await _marketBroadcaster.NotifyUserBalancesAsync(
            accountId,
            [WalletService.MapBalanceDto(quoteWallet, priceMap)],
            cancellationToken);
    }
}
