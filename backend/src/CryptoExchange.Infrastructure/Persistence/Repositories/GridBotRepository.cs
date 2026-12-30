using Microsoft.EntityFrameworkCore;
using CryptoExchange.Application.Features.GridBots;
using CryptoExchange.Domain.Automation;

namespace CryptoExchange.Infrastructure.Persistence.Repositories;

public sealed class GridBotRepository : IGridBotRepository
{
    private readonly ExchangeDbContext _dbContext;

    public GridBotRepository(ExchangeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<GridBot>> GetByAccountIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.GridBots
            .AsNoTracking()
            .Where(bot => bot.AccountId == accountId)
            .OrderByDescending(bot => bot.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<GridBot?> FindByIdForUpdateAsync(Guid botId, CancellationToken cancellationToken = default)
    {
        return _dbContext.GridBots
            .FromSqlInterpolated($"SELECT * FROM grid_bots WHERE id = {botId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GridBot>> GetRunningBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        string normalized = symbol.Trim().ToUpperInvariant();

        return await _dbContext.GridBots
            .AsNoTracking()
            .Where(bot => bot.Symbol == normalized && bot.Status == GridBotStatus.Running)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(GridBot bot, CancellationToken cancellationToken = default)
    {
        await _dbContext.GridBots.AddAsync(bot, cancellationToken);
    }
}
