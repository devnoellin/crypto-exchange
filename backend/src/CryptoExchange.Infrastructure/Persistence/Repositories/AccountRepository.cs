using Microsoft.EntityFrameworkCore;
using CryptoExchange.Application.Features.Accounts;
using CryptoExchange.Domain.Accounts;

namespace CryptoExchange.Infrastructure.Persistence.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly ExchangeDbContext _dbContext;

    public AccountRepository(ExchangeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(account => account.Id == id, cancellationToken);
    }

    public Task<UserAccount?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        return _dbContext.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(account => account.Email == normalizedEmail, cancellationToken);
    }

    public async Task AddAsync(UserAccount account, CancellationToken cancellationToken = default)
    {
        await _dbContext.Accounts.AddAsync(account, cancellationToken);
    }
}
