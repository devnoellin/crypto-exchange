using CryptoExchange.Domain.Accounts;

namespace CryptoExchange.Application.Ports;

public interface IJwtTokenGenerator
{
    (string AccessToken, DateTimeOffset ExpiresAt) GenerateToken(UserAccount account);
}
