using CryptoExchange.Domain.Automation;

namespace CryptoExchange.Application.Features.GridBots;

public interface IGridBotRepository
{
    Task<IReadOnlyList<GridBot>> GetByAccountIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    Task<GridBot?> FindByIdForUpdateAsync(Guid botId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GridBot>> GetRunningBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default);

    Task AddAsync(GridBot bot, CancellationToken cancellationToken = default);
}
