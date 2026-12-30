using CryptoExchange.Application.Ports;

namespace CryptoExchange.Infrastructure.Persistence;

public sealed class DatabaseHealthChecker : IDatabaseHealthChecker
{
    private readonly ExchangeDbContext _dbContext;

    public DatabaseHealthChecker(ExchangeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.Database.CanConnectAsync(cancellationToken);
    }
}
