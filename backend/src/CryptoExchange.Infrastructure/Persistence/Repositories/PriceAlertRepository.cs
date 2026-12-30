using Microsoft.EntityFrameworkCore;
using CryptoExchange.Application.Features.Alerts;
using CryptoExchange.Domain.Automation;

namespace CryptoExchange.Infrastructure.Persistence.Repositories;

public sealed class PriceAlertRepository : IPriceAlertRepository
{
    private readonly ExchangeDbContext _dbContext;

    public PriceAlertRepository(ExchangeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PriceAlert>> GetByAccountIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.PriceAlerts
            .AsNoTracking()
            .Where(alert => alert.AccountId == accountId)
            .OrderByDescending(alert => alert.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<PriceAlert?> FindByIdAsync(Guid alertId, CancellationToken cancellationToken = default)
    {
        return _dbContext.PriceAlerts.FirstOrDefaultAsync(alert => alert.Id == alertId, cancellationToken);
    }

    public async Task<IReadOnlyList<PriceAlert>> GetActiveBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        string normalized = symbol.Trim().ToUpperInvariant();

        return await _dbContext.PriceAlerts
            .Where(alert => alert.Symbol == normalized && !alert.IsTriggered)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(PriceAlert alert, CancellationToken cancellationToken = default)
    {
        await _dbContext.PriceAlerts.AddAsync(alert, cancellationToken);
    }

    public void Remove(PriceAlert alert)
    {
        _dbContext.PriceAlerts.Remove(alert);
    }
}
