using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using CryptoExchange.Domain.Orders;
using CryptoExchange.Infrastructure.Persistence;
using CryptoExchange.Infrastructure.Seeding;

namespace CryptoExchange.Infrastructure.Background;

/// <summary>
/// 背景系統造市資料定期清理排程：
/// 僅針對系統造市商帳戶（MarketMaker / MarketTaker）清理超過 24 小時的已結案委託、
/// 系統資金流水與雙方皆為系統帳戶的舊成交紀錄，徹底避免 PostgreSQL 長時間執行膨脹，
/// 同時 100% 保留所有真實使用者的委託、成交與帳本紀錄。
/// </summary>
public sealed partial class SystemDataRetentionHostedService : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan RetentionWindow = TimeSpan.FromHours(24);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SystemDataRetentionHostedService> _logger;

    public SystemDataRetentionHostedService(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        ILogger<SystemDataRetentionHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // 避開啟動高峰，啟動後 5 分鐘執行首次檢查
        await Task.Delay(TimeSpan.FromMinutes(5), _timeProvider, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredSystemRecordsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogRetentionCleanupWarning(_logger, ex);
            }

            await Task.Delay(CleanupInterval, _timeProvider, stoppingToken);
        }
    }

    private async Task CleanupExpiredSystemRecordsAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();
        ExchangeDbContext dbContext = scope.ServiceProvider.GetRequiredService<ExchangeDbContext>();

        DateTimeOffset cutoff = _timeProvider.GetUtcNow().Subtract(RetentionWindow);
        Guid[] systemAccountIds =
        [
            SystemAccounts.MarketMakerAccountId,
            SystemAccounts.MarketTakerAccountId
        ];

        int deletedOrders = await dbContext.Orders
            .Where(order =>
                systemAccountIds.Contains(order.AccountId) &&
                (order.Status == OrderStatus.Filled || order.Status == OrderStatus.Cancelled) &&
                order.UpdatedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);

        int deletedLedgers = await dbContext.WalletLedgers
            .Where(ledger =>
                systemAccountIds.Contains(ledger.AccountId) &&
                ledger.CreatedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);

        int deletedTrades = await dbContext.Trades
            .Where(trade =>
                systemAccountIds.Contains(trade.BuyerAccountId) &&
                systemAccountIds.Contains(trade.SellerAccountId) &&
                trade.ExecutedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedOrders > 0 || deletedLedgers > 0 || deletedTrades > 0)
        {
            LogRetentionCleanupCompleted(_logger, deletedOrders, deletedLedgers, deletedTrades);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "系統造市歷史資料定期清理失敗，將於下個週期重試")]
    private static partial void LogRetentionCleanupWarning(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "系統造市舊資料清理完成：已刪除 {Orders} 筆委託、{Ledgers} 筆帳本、{Trades} 筆系統成交")]
    private static partial void LogRetentionCleanupCompleted(ILogger logger, int orders, int ledgers, int trades);
}
