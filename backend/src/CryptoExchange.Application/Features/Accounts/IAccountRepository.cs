using CryptoExchange.Domain.Accounts;

namespace CryptoExchange.Application.Features.Accounts;

public interface IAccountRepository
{
    Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<UserAccount?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    Task AddAsync(UserAccount account, CancellationToken cancellationToken = default);
}
