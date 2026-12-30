using CryptoExchange.Domain.Automation;

namespace CryptoExchange.Application.Features.Alerts;

public interface IPriceAlertRepository
{
    Task<IReadOnlyList<PriceAlert>> GetByAccountIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    Task<PriceAlert?> FindByIdAsync(Guid alertId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PriceAlert>> GetActiveBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default);

    Task AddAsync(PriceAlert alert, CancellationToken cancellationToken = default);

    void Remove(PriceAlert alert);
}
